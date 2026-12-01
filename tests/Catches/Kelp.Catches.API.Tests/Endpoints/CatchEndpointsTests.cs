using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Domain.Catches;
using Kelp.Catches.Domain.KnownTrips;
using Kelp.ServiceDefaults.Dapr;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kelp.Catches.API.Tests.Endpoints;

public class CatchEndpointsTests : IAsyncLifetime
{
    private readonly CatchesApiFixture _fixture;

    public CatchEndpointsTests(CatchesApiFixture fixture)
    {
        _fixture = fixture;
        _fixture.Factory.TripsLookup.Reset();
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _fixture.ResetAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LogCatch_Given_OnlyASpeciesOnTheAnglersKnownTrip_Then_GetCatchesListsIt()
    {
        // Arrange
        var (anglerId, tripId) = await StartKnownTripAsync();
        var client = _fixture.CreateClient(anglerId);

        // Act
        var catchId = await LogCatchAsync(client, new LogCatchRequest(tripId, "Pike", null, null, null, null, null));

        // Assert
        var catches = await GetCatchesAsync(client, tripId);
        Assert.Equal(
            [new CatchResponse(catchId, tripId, anglerId, "Pike", null, null, null, null, CatchesApiFactory.ServerNow)],
            catches);
    }

    [Fact]
    public async Task LogCatch_Given_EveryOptionalField_Then_GetCatchesListsThemAll()
    {
        // Arrange
        var (anglerId, tripId) = await StartKnownTripAsync();
        var client = _fixture.CreateClient(anglerId);

        // Act
        var catchId = await LogCatchAsync(client, new LogCatchRequest(tripId, "RainbowTrout", 54.5m, 1.85m,
            "The deep bend", "Took a green streamer", new LocationRequest(55.6761, 12.5683)));

        // Assert
        var catches = await GetCatchesAsync(client, tripId);
        Assert.Equal(
            [
                new CatchResponse(catchId, tripId, anglerId, "RainbowTrout", 54.5m, 1.85m, "The deep bend",
                    "Took a green streamer", CatchesApiFactory.ServerNow)
            ],
            catches);
    }

    [Fact]
    public async Task LogCatch_Given_Location_Then_StoresItWithTheCatch()
    {
        // Arrange
        var (anglerId, tripId) = await StartKnownTripAsync();

        // Act
        var catchId = await LogCatchAsync(_fixture.CreateClient(anglerId),
            new LogCatchRequest(tripId, "Perch", null, null, null, null, new LocationRequest(55.6761, 12.5683)));

        // Assert
        await using var scope = _fixture.CreateScope();
        var stored = await _fixture.GetDbContext(scope).Catches.SingleAsync(c => c.Id == catchId, Ct);
        Assert.Equal(new Location(55.6761, 12.5683), stored.Location);
    }

    [Fact]
    public async Task LogCatch_Given_ValidRequest_Then_WritesCatchLoggedToTheOutbox()
    {
        // Arrange
        var (anglerId, tripId) = await StartKnownTripAsync();

        // Act
        var catchId = await LogCatchAsync(_fixture.CreateClient(anglerId),
            new LogCatchRequest(tripId, "RainbowTrout", 54.5m, 1.85m, "The deep bend", "A note", null));

        // Assert
        await using var scope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(scope).Set<OutboxMessage>().ToListAsync(Ct);
        var row = Assert.Single(rows);
        Assert.Multiple(() =>
        {
            Assert.Equal("catch-logged", row.Topic);
            Assert.Null(row.SentAt);
            Assert.Equal(
                new CatchLoggedEvent(catchId, tripId, anglerId, "RainbowTrout", 54.5m, 1.85m, "The deep bend", CatchesApiFactory.ServerNow),
                JsonSerializer.Deserialize<CatchLoggedEvent>(row.Payload, KelpJson.SerializerOptions));
        });
    }

    [Fact]
    public async Task LogCatch_Given_AnotherAnglersTrip_Then_ReturnsStatus403AndLogsNothing()
    {
        // Arrange
        var (_, tripId) = await StartKnownTripAsync();
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var response = await client.PostAsJsonAsync("/api/catches", new LogCatchRequest(tripId, "Pike", null, null, null, null, null), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(await GetCatchesAsync(client, tripId));
    }

    [Fact]
    public async Task LogCatch_Given_AFinishedTrip_Then_ReturnsStatus409WithTheReason()
    {
        // Arrange
        var (anglerId, tripId) = await StartKnownTripAsync();
        await using (var scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IKnownTripRepository>();
            var knownTrip = await repository.GetKnownTripAsync(tripId);
            knownTrip!.Finish();
            await repository.SaveChangesAsync();
        }

        // Act
        var response = await _fixture.CreateClient(anglerId)
            .PostAsJsonAsync("/api/catches", new LogCatchRequest(tripId, "Pike", null, null, null, null, null), Ct);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal(
                "This Trip has been finished, so no more Catches can be logged on it.",
                problem.GetProperty("detail").GetString());
        });
    }

    [Fact]
    public async Task LogCatch_Given_ATripOnlyTripsKnows_Then_GetCatchesListsIt()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        _fixture.Factory.TripsLookup.Setup(l => l.FindTripAsync(tripId)).ReturnsAsync(KnownTrip.Started(tripId, anglerId));
        var client = _fixture.CreateClient(anglerId);

        // Act
        var catchId = await LogCatchAsync(client, new LogCatchRequest(tripId, "Pike", null, null, null, null, null));

        // Assert
        var catches = await GetCatchesAsync(client, tripId);
        Assert.Equal([catchId], catches.Select(c => c.Id));
    }

    [Fact]
    public async Task LogCatch_Given_ATripTripsAnsweredForBefore_Then_LogsTheCatchWithoutAskingTripsAgain()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        _fixture.Factory.TripsLookup.Setup(l => l.FindTripAsync(tripId)).ReturnsAsync(KnownTrip.Started(tripId, anglerId));
        var client = _fixture.CreateClient(anglerId);
        await LogCatchAsync(client, new LogCatchRequest(tripId, "Pike", null, null, null, null, null));
        _fixture.Factory.TripsLookup.Reset();

        // Act
        var response = await client.PostAsJsonAsync("/api/catches", new LogCatchRequest(tripId, "Perch", null, null, null, null, null), Ct);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            _fixture.Factory.TripsLookup.Verify(l => l.FindTripAsync(It.IsAny<Guid>()), Times.Never);
        });
    }

    [Fact]
    public async Task LogCatch_Given_ATripNeitherCatchesNorTripsKnows_Then_ReturnsStatus404()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var response = await client.PostAsJsonAsync("/api/catches", new LogCatchRequest(Guid.NewGuid(), "Pike", null, null, null, null, null), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task LogCatch_Given_AnUnknownTripWhileTripsIsUnreachable_Then_ReturnsStatus503AndLogsNothing()
    {
        // Arrange
        var tripId = Guid.NewGuid();
        _fixture.Factory.TripsLookup.Setup(l => l.FindTripAsync(tripId))
            .ThrowsAsync(new TripsUnavailableException("Trips could not be reached."));
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var response = await client.PostAsJsonAsync("/api/catches", new LogCatchRequest(tripId, "Pike", null, null, null, null, null), Ct);

        // Assert
        var catches = await GetCatchesAsync(client, tripId);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.Empty(catches);
        });
    }

    [Theory]
    [InlineData("Carp", null, null)]
    [InlineData("pike", null, null)]
    [InlineData("Pike", "-1", null)]
    [InlineData("Pike", null, "-0.5")]
    public async Task LogCatch_Given_InvalidInput_Then_ReturnsStatus400AndLogsNothing(string species, string? lengthCm, string? weightKg)
    {
        // Arrange
        var (anglerId, tripId) = await StartKnownTripAsync();
        var client = _fixture.CreateClient(anglerId);
        var request = new LogCatchRequest(tripId, species, ParseOrNull(lengthCm), ParseOrNull(weightKg), null, null, null);

        // Act
        var response = await client.PostAsJsonAsync("/api/catches", request, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await GetCatchesAsync(client, tripId));
    }

    [Fact]
    public async Task GetCatches_Given_CatchesOnTwoTrips_Then_ListsOnlyThatTripsToAnyAngler()
    {
        // Arrange
        var (anglerId, tripId) = await StartKnownTripAsync();
        var (otherAnglerId, otherTripId) = await StartKnownTripAsync();
        var client = _fixture.CreateClient(anglerId);
        var first = await LogCatchAsync(client, new LogCatchRequest(tripId, "Pike", null, null, null, null, null));
        await LogCatchAsync(_fixture.CreateClient(otherAnglerId), new LogCatchRequest(otherTripId, "Perch", null, null, null, null, null));
        var second = await LogCatchAsync(client, new LogCatchRequest(tripId, "Salmon", null, null, null, null, null));

        // Act
        var catches = await GetCatchesAsync(_fixture.CreateClient(otherAnglerId), tripId);

        // Assert
        // The fixed clock gives every Catch the same LoggedAt, so only membership is checked, not order.
        Assert.Equal(new HashSet<Guid> { first, second }, catches.Select(c => c.Id).ToHashSet());
    }

    [Fact]
    public async Task GetSpecies_Given_TheFixedList_Then_ReturnsTheSevenSpeciesWithDisplayNames()
    {
        // Act
        var species = await _fixture.CreateClient(Guid.NewGuid())
            .GetFromJsonAsync<List<SpeciesResponse>>("/api/species", Ct);

        // Assert
        Assert.Equal(
            [
                new SpeciesResponse("Salmon", "Salmon"),
                new SpeciesResponse("Perch", "Perch"),
                new SpeciesResponse("Pike", "Pike"),
                new SpeciesResponse("RainbowTrout", "Rainbow trout"),
                new SpeciesResponse("SeaTrout", "Sea trout"),
                new SpeciesResponse("BrownTrout", "Brown trout"),
                new SpeciesResponse("Grayling", "Grayling"),
            ],
            species);
    }

    [Theory]
    [InlineData("POST", "/api/catches")]
    [InlineData("GET", "/api/catches?tripId=3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01")]
    [InlineData("GET", "/api/species")]
    public async Task CatchesEndpoint_Given_NoAnglerHeader_Then_ReturnsStatus401(string method, string url)
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST") request.Content = JsonContent.Create(new LogCatchRequest(Guid.NewGuid(), "Pike", null, null, null, null, null));

        // Act
        var response = await client.SendAsync(request, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static decimal? ParseOrNull(string? value) => value is null ? null : decimal.Parse(value);

    // A Trip Catches knows about, because its trip-started arrived.
    private async Task<(Guid AnglerId, Guid TripId)> StartKnownTripAsync()
    {
        var anglerId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        await _fixture.CreateClient(null).DeliverTripStartedAsync(tripId, anglerId);
        return (anglerId, tripId);
    }

    private static async Task<Guid> LogCatchAsync(HttpClient client, LogCatchRequest request)
    {
        var response = await client.PostAsJsonAsync("/api/catches", request, Ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(Ct);
    }

    private static async Task<List<CatchResponse>> GetCatchesAsync(HttpClient client, Guid tripId)
        => await client.GetFromJsonAsync<List<CatchResponse>>($"/api/catches?tripId={tripId}", Ct) ?? [];
}
