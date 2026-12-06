using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kelp.ServiceDefaults.Dapr;
using Kelp.ServiceDefaults.Outbox;
using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Kelp.Trips.Domain.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Trips.API.Tests.Endpoints;

public class TripEndpointsTests : IAsyncLifetime
{
    private readonly TripsApiFixture _fixture;

    public TripEndpointsTests(TripsApiFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _fixture.ResetAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartTrip_Given_SpotNameAndLocation_Then_GetTripReturnsItActiveWithTheServersStartTime()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var client = _fixture.CreateClient(anglerId);

        // Act
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", new LocationRequest(55.6761, 12.5683)));
        var trip = await client.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);

        // Assert
        Assert.Equal(
            new TripResponse(tripId, anglerId, "Old mill weir", TripsApiFactory.ServerNow, null, 0),
            trip);
    }

    [Fact]
    public async Task StartTrip_Given_Location_Then_StoresItAsTheStartLocation()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var tripId = await StartTripAsync(client, new StartTripRequest(null, new LocationRequest(55.6761, 12.5683)));

        // Assert
        await using var scope = _fixture.CreateScope();
        var stored = await _fixture.GetDbContext(scope).Trips.SingleAsync(t => t.Id == tripId, Ct);
        Assert.Equal(new Location(55.6761, 12.5683), stored.StartLocation);
    }

    [Fact]
    public async Task StartTrip_Given_NoSpotNameAndNoLocation_Then_StartsTheTrip()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var client = _fixture.CreateClient(anglerId);

        // Act
        var tripId = await StartTripAsync(client, new StartTripRequest(null, null));

        // Assert
        var trip = await client.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Equal(new TripResponse(tripId, anglerId, null, TripsApiFactory.ServerNow, null, 0), trip);
    }

    [Fact]
    public async Task StartTrip_Given_AnglerAlreadyHasAnActiveTrip_Then_ReturnsStatus409()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());
        await StartTripAsync(client, new StartTripRequest("Old mill weir", null));

        // Act
        var response = await client.PostAsJsonAsync("/api/trips", new StartTripRequest("Reed bed", null), Ct);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(
                "You already have an active Trip. Finish it before starting a new one.",
                problem.GetProperty("detail").GetString());
        });
    }

    [Fact]
    public async Task SaveChanges_Given_ASecondActiveTripRacedPastTheCheck_Then_ThrowConflictExceptionAndWritesNoOutboxRow()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        await StartTripAsync(_fixture.CreateClient(anglerId), new StartTripRequest("Old mill weir", null));
        await using var scope = _fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITripRepository>();
        var racingTrip = Trip.Start(anglerId, "Reed bed", null, TripsApiFactory.ServerNow);
        await repository.AddTripAsync(racingTrip);
        repository.AddToOutbox(new TripStartedEvent(racingTrip.Id, anglerId, "Reed bed", TripsApiFactory.ServerNow));

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(repository.SaveChangesAsync);
        await using var readScope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(readScope).Set<OutboxMessage>().ToListAsync(Ct);
        Assert.DoesNotContain(rows, m => JsonSerializer.Deserialize<TripStartedEvent>(m.Payload, KelpJson.SerializerOptions)?.TripId == racingTrip.Id);
    }

    [Fact]
    public async Task StartTrip_Given_AnotherAnglerHasAnActiveTrip_Then_StartsTheTrip()
    {
        // Arrange
        await StartTripAsync(_fixture.CreateClient(Guid.NewGuid()), new StartTripRequest("Old mill weir", null));
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var response = await client.PostAsJsonAsync("/api/trips", new StartTripRequest("Old mill weir", null), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task StartTrip_Given_SpotNameTooLong_Then_ReturnsStatus400()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var response = await client.PostAsJsonAsync("/api/trips", new StartTripRequest(new string('a', Trip.SpotNameMaxLength + 1), null), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StartTrip_Given_ValidRequest_Then_WritesTripStartedToTheOutbox()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var client = _fixture.CreateClient(anglerId);

        // Act
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", new LocationRequest(55.6761, 12.5683)));

        // Assert
        await using var scope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(scope).Set<OutboxMessage>().ToListAsync(Ct);
        var row = Assert.Single(rows, m => JsonSerializer.Deserialize<TripStartedEvent>(m.Payload, KelpJson.SerializerOptions)?.TripId == tripId);
        Assert.Multiple(() =>
        {
            Assert.Equal("trip-started", row.Topic);
            Assert.Null(row.SentAt);
            Assert.Equal(
                new TripStartedEvent(tripId, anglerId, "Old mill weir", TripsApiFactory.ServerNow),
                JsonSerializer.Deserialize<TripStartedEvent>(row.Payload, KelpJson.SerializerOptions));
        });
    }

    [Fact]
    public async Task GetTrip_Given_UnknownId_Then_ReturnsStatus404()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var response = await client.GetAsync($"/api/trips/{Guid.NewGuid()}", Ct);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetActiveTrips_Given_TwoAnglersStartedTrips_Then_ListsBoth()
    {
        // Arrange
        var jonas = Guid.NewGuid();
        var sofie = Guid.NewGuid();
        var jonasTripId = await StartTripAsync(_fixture.CreateClient(jonas), new StartTripRequest("Old mill weir", null));
        var sofieTripId = await StartTripAsync(_fixture.CreateClient(sofie), new StartTripRequest(null, null));

        // Act
        var activeTrips = await _fixture.CreateClient(jonas).GetFromJsonAsync<List<ActiveTripResponse>>("/api/trips/active", Ct);

        // Assert
        Assert.NotNull(activeTrips);
        Assert.Multiple(() =>
        {
            Assert.Contains(new ActiveTripResponse(jonas, jonasTripId, "Old mill weir", TripsApiFactory.ServerNow, 0), activeTrips);
            Assert.Contains(new ActiveTripResponse(sofie, sofieTripId, null, TripsApiFactory.ServerNow, 0), activeTrips);
        });
    }

    [Fact]
    public async Task FinishTrip_Given_TheOwnersActiveTrip_Then_GetTripShowsItFinishedAtTheServersTime()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var client = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", null));

        // Act
        var response = await client.PostAsync($"/api/trips/{tripId}/finish", null, Ct);

        // Assert
        var trip = await client.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(
                new TripResponse(tripId, anglerId, "Old mill weir", TripsApiFactory.ServerNow, TripsApiFactory.ServerNow, 0),
                trip);
        });
    }

    [Fact]
    public async Task FinishTrip_Given_TheOwnersActiveTrip_Then_WritesTripFinishedWithTheCatchCountToTheOutbox()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var client = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", null));
        await client.DeliverCatchLoggedAsync(Guid.NewGuid(), tripId, anglerId);
        await client.DeliverCatchLoggedAsync(Guid.NewGuid(), tripId, anglerId);

        // Act
        await FinishTripAsync(client, tripId);

        // Assert
        await using var scope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(scope).Set<OutboxMessage>().Where(m => m.Topic == "trip-finished").ToListAsync(Ct);
        var row = Assert.Single(rows);
        Assert.Multiple(() =>
        {
            Assert.Null(row.SentAt);
            Assert.Equal(
                new TripFinishedEvent(tripId, anglerId, TripsApiFactory.ServerNow, TripsApiFactory.ServerNow, 2),
                JsonSerializer.Deserialize<TripFinishedEvent>(row.Payload, KelpJson.SerializerOptions));
        });
    }

    [Fact]
    public async Task FinishTrip_Given_TheOwnerFinishedTheirTrip_Then_TheyCanStartANewOne()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", null));
        await FinishTripAsync(client, tripId);

        // Act
        var response = await client.PostAsJsonAsync("/api/trips", new StartTripRequest("Reed bed", null), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task FinishTrip_Given_AnotherAnglersTrip_Then_ReturnsStatus403AndLeavesItActive()
    {
        // Arrange
        var owner = _fixture.CreateClient(Guid.NewGuid());
        var tripId = await StartTripAsync(owner, new StartTripRequest("Old mill weir", null));

        // Act
        var response = await _fixture.CreateClient(Guid.NewGuid()).PostAsync($"/api/trips/{tripId}/finish", null, Ct);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var trip = await owner.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal("You can only finish your own Trip.", problem.GetProperty("detail").GetString());
            Assert.Null(trip?.FinishedAt);
        });
    }

    [Fact]
    public async Task FinishTrip_Given_AFinishedTrip_Then_ReturnsStatus409AndWritesNoSecondEvent()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", null));
        await FinishTripAsync(client, tripId);

        // Act
        var response = await client.PostAsync($"/api/trips/{tripId}/finish", null, Ct);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        await using var scope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(scope).Set<OutboxMessage>().Where(m => m.Topic == "trip-finished").ToListAsync(Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("This Trip has already been finished.", problem.GetProperty("detail").GetString());
            Assert.Single(rows);
        });
    }

    [Fact]
    public async Task SaveChanges_Given_ASecondFinishRacedPastTheCheck_Then_ThrowConflictExceptionAndWritesNoSecondEvent()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = await StartTripAsync(_fixture.CreateClient(anglerId), new StartTripRequest("Old mill weir", null));
        await using var firstScope = _fixture.CreateScope();
        await using var racingScope = _fixture.CreateScope();
        var first = firstScope.ServiceProvider.GetRequiredService<ITripRepository>();
        var racing = racingScope.ServiceProvider.GetRequiredService<ITripRepository>();
        var firstTrip = await first.GetByIdAsync(tripId);
        var racingTrip = await racing.GetByIdAsync(tripId);
        Assert.NotNull(firstTrip);
        Assert.NotNull(racingTrip);
        firstTrip.Finish(TripsApiFactory.ServerNow);
        first.AddToOutbox(new TripFinishedEvent(tripId, anglerId, TripsApiFactory.ServerNow, TripsApiFactory.ServerNow, 0));
        await first.SaveChangesAsync();
        racingTrip.Finish(TripsApiFactory.ServerNow.AddSeconds(1));
        racing.AddToOutbox(new TripFinishedEvent(tripId, anglerId, TripsApiFactory.ServerNow, TripsApiFactory.ServerNow.AddSeconds(1), 0));

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ConflictException>(racing.SaveChangesAsync);
        await using var readScope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(readScope).Set<OutboxMessage>().Where(m => m.Topic == "trip-finished").ToListAsync(Ct);
        var trip = await _fixture.CreateClient(anglerId).GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal("This Trip has already been finished.", exception.Message);
            Assert.Single(rows);
            Assert.Equal(TripsApiFactory.ServerNow, trip?.FinishedAt);
        });
    }

    [Fact]
    public async Task FinishTrip_Given_ACatchLoggedArrivesAfterTheFinish_Then_StillCountsIt()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var client = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", null));
        await FinishTripAsync(client, tripId);

        // Act
        await client.DeliverCatchLoggedAsync(Guid.NewGuid(), tripId, anglerId);

        // Assert
        var trip = await client.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(1, trip?.CatchCount);
            Assert.Equal(TripsApiFactory.ServerNow, trip?.FinishedAt);
        });
    }

    [Fact]
    public async Task FinishTrip_Given_UnknownId_Then_ReturnsStatus404()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var response = await client.PostAsync($"/api/trips/{Guid.NewGuid()}/finish", null, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetActiveTrips_Given_AFinishedTrip_Then_LeavesItOut()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", null));
        await FinishTripAsync(client, tripId);

        // Act
        var activeTrips = await client.GetFromJsonAsync<List<ActiveTripResponse>>("/api/trips/active", Ct);

        // Assert
        Assert.DoesNotContain(activeTrips ?? [], t => t.TripId == tripId);
    }

    [Fact]
    public async Task GetAnglerTrips_Given_TheAnglerHasTrips_Then_ReturnsThemWithTheirCatchCounts()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var client = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(client, new StartTripRequest("Old mill weir", null));
        await client.DeliverCatchLoggedAsync(Guid.NewGuid(), tripId, anglerId);
        await FinishTripAsync(client, tripId);

        // Act
        var trips = await _fixture.CreateClient(Guid.NewGuid()).GetFromJsonAsync<List<TripResponse>>($"/api/trips?anglerId={anglerId}", Ct);

        // Assert
        Assert.Equal(
            [new TripResponse(tripId, anglerId, "Old mill weir", TripsApiFactory.ServerNow, TripsApiFactory.ServerNow, 1)],
            trips);
    }

    [Fact]
    public async Task GetAnglerTrips_Given_TripsStartedAtDifferentTimes_Then_ListsTheNewestFirst()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var oldest = Trip.Start(anglerId, "Reed bed", null, TripsApiFactory.ServerNow.AddDays(-2));
        var newest = Trip.Start(anglerId, null, null, TripsApiFactory.ServerNow);
        var middle = Trip.Start(anglerId, "Old mill weir", null, TripsApiFactory.ServerNow.AddDays(-1));
        oldest.Finish(TripsApiFactory.ServerNow.AddDays(-2).AddHours(3));
        middle.Finish(TripsApiFactory.ServerNow.AddDays(-1).AddHours(2));
        await using (var scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ITripRepository>();
            await repository.AddTripAsync(oldest);
            await repository.AddTripAsync(newest);
            await repository.AddTripAsync(middle);
            await repository.SaveChangesAsync();
        }

        // Act
        var trips = await _fixture.CreateClient(anglerId).GetFromJsonAsync<List<TripResponse>>($"/api/trips?anglerId={anglerId}", Ct);

        // Assert
        Assert.Equal([newest.Id, middle.Id, oldest.Id], trips?.Select(t => t.Id));
    }

    [Fact]
    public async Task GetAnglerTrips_Given_AnotherAnglerHasTrips_Then_LeavesThemOut()
    {
        // Arrange
        var jonas = Guid.NewGuid();
        var sofie = Guid.NewGuid();
        var jonasTripId = await StartTripAsync(_fixture.CreateClient(jonas), new StartTripRequest("Old mill weir", null));
        await StartTripAsync(_fixture.CreateClient(sofie), new StartTripRequest("Reed bed", null));

        // Act
        var trips = await _fixture.CreateClient(jonas).GetFromJsonAsync<List<TripResponse>>($"/api/trips?anglerId={jonas}", Ct);

        // Assert
        Assert.Equal([jonasTripId], trips?.Select(t => t.Id));
    }

    [Fact]
    public async Task GetAnglerTrips_Given_TheAnglerHasNoTrips_Then_ReturnsAnEmptyList()
    {
        // Arrange
        var client = _fixture.CreateClient(Guid.NewGuid());

        // Act
        var trips = await client.GetFromJsonAsync<List<TripResponse>>($"/api/trips?anglerId={Guid.NewGuid()}", Ct);

        // Assert
        Assert.Equal([], trips);
    }

    [Theory]
    [InlineData("POST", "/api/trips")]
    [InlineData("GET", "/api/trips?anglerId=3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01")]
    [InlineData("GET", "/api/trips/3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01")]
    [InlineData("GET", "/api/trips/active")]
    [InlineData("POST", "/api/trips/3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01/finish")]
    public async Task TripsEndpoint_Given_NoAnglerHeader_Then_ReturnsStatus401(string method, string url)
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (url == "/api/trips") request.Content = JsonContent.Create(new StartTripRequest(null, null));

        // Act
        var response = await client.SendAsync(request, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<Guid> StartTripAsync(HttpClient client, StartTripRequest request)
    {
        var response = await client.PostAsJsonAsync("/api/trips", request, Ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(Ct);
    }

    private static async Task FinishTripAsync(HttpClient client, Guid tripId)
    {
        var response = await client.PostAsync($"/api/trips/{tripId}/finish", null, Ct);
        response.EnsureSuccessStatusCode();
    }
}
