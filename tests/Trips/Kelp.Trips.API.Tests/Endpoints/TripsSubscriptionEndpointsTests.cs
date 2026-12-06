using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kelp.ServiceDefaults.Dapr;
using Kelp.ServiceDefaults.Outbox;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Kelp.Trips.Domain.Trips;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Kelp.Trips.API.Tests.Endpoints;

public class TripsSubscriptionEndpointsTests : IAsyncLifetime
{
    private static readonly Location StartLocation = new(55.6761, 12.5683);
    private static readonly Conditions Captured = new(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero));

    private readonly TripsApiFixture _fixture;
    private readonly Mock<IConditionsLookup> _conditionsLookup;

    public TripsSubscriptionEndpointsTests(TripsApiFixture fixture)
    {
        _fixture = fixture;
        _conditionsLookup = fixture.Factory.ConditionsLookup;
        _conditionsLookup.Reset();
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _fixture.ResetAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CatchLogged_Given_ANewCatchOnAKnownTrip_Then_AnswersSuccessAndTheTripCountsIt()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var angler = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(angler);

        // Act
        var response = await _fixture.CreateClient(null).PostAsync("/subscriptions/catch-logged", CloudEvents.CatchLogged(Guid.NewGuid(), tripId, anglerId), Ct);

        // Assert
        var trip = await angler.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(1, trip?.CatchCount);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task CatchLogged_Given_TwoDifferentCatches_Then_TheActiveTripCountsBoth()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var angler = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(angler);
        var subscriber = _fixture.CreateClient(null);
        await subscriber.DeliverCatchLoggedAsync(Guid.NewGuid(), tripId, anglerId);

        // Act
        await subscriber.DeliverCatchLoggedAsync(Guid.NewGuid(), tripId, anglerId);

        // Assert
        var activeTrips = await angler.GetFromJsonAsync<List<ActiveTripResponse>>("/api/trips/active", Ct);
        var activeTrip = Assert.Single(activeTrips ?? [], t => t.TripId == tripId);
        Assert.Equal(2, activeTrip.CatchCount);
    }

    [Fact]
    public async Task CatchLogged_Given_TheSameEventDeliveredTwice_Then_AnswersSuccessAndCountsTheCatchOnce()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var angler = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(angler);
        var catchId = Guid.NewGuid();
        var subscriber = _fixture.CreateClient(null);
        await subscriber.DeliverCatchLoggedAsync(catchId, tripId, anglerId);

        // Act
        var response = await subscriber.PostAsync("/subscriptions/catch-logged", CloudEvents.CatchLogged(catchId, tripId, anglerId), Ct);

        // Assert
        var trip = await angler.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(1, trip?.CatchCount);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task CatchLogged_Given_ATripTripsDoesNotKnow_Then_AnswersRetry()
    {
        // Arrange
        var subscriber = _fixture.CreateClient(null);

        // Act
        var response = await subscriber.PostAsync("/subscriptions/catch-logged", CloudEvents.CatchLogged(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("RETRY", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task SaveChanges_Given_ADuplicateCatchRacedPastTheCheck_Then_KeepsOneCountWithoutThrowing()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var angler = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(angler);
        var catchId = Guid.NewGuid();
        await using var scope = _fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITripRepository>();
        var staleTrip = await repository.GetByIdAsync(tripId);
        await _fixture.CreateClient(null).DeliverCatchLoggedAsync(catchId, tripId, anglerId);
        staleTrip!.CountCatch(catchId);

        // Act
        await repository.SaveChangesAsync();

        // Assert
        var trip = await angler.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Equal(1, trip?.CatchCount);
    }

    [Fact]
    public async Task TripStarted_Given_ATripWithAStartLocation_Then_AnswersSuccessAndGetTripIncludesTheConditionsForItsStart()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var angler = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(angler, new LocationRequest(55.6761, 12.5683));
        _conditionsLookup.Setup(l => l.LookupAsync(StartLocation, TripsApiFactory.ServerNow)).ReturnsAsync(Captured);

        // Act
        var response = await _fixture.CreateClient(null).PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(tripId, anglerId, TripsApiFactory.ServerNow), Ct);

        // Assert
        var trip = await angler.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(new ConditionsResponse(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero)), trip?.Conditions);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task TripStarted_Given_ATripWithAStartLocation_Then_AddsTripConditionsCapturedToTheOutbox()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = await StartTripAsync(_fixture.CreateClient(anglerId), new LocationRequest(55.6761, 12.5683));
        _conditionsLookup.Setup(l => l.LookupAsync(StartLocation, TripsApiFactory.ServerNow)).ReturnsAsync(Captured);

        // Act
        await _fixture.CreateClient(null).PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(tripId, anglerId, TripsApiFactory.ServerNow), Ct);

        // Assert
        await using var scope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(scope).Set<OutboxMessage>().Where(m => m.Topic == "trip-conditions-captured").ToListAsync(Ct);
        var row = Assert.Single(rows);
        Assert.Multiple(() =>
        {
            Assert.Null(row.SentAt);
            Assert.Equal(
                new TripConditionsCapturedEvent(tripId, Captured),
                JsonSerializer.Deserialize<TripConditionsCapturedEvent>(row.Payload, KelpJson.SerializerOptions));
        });
    }

    [Fact]
    public async Task TripStarted_Given_TheSameEventDeliveredTwice_Then_AnswersSuccessAndAsksConditionsOnce()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = await StartTripAsync(_fixture.CreateClient(anglerId), new LocationRequest(55.6761, 12.5683));
        _conditionsLookup.Setup(l => l.LookupAsync(StartLocation, TripsApiFactory.ServerNow)).ReturnsAsync(Captured);
        var subscriber = _fixture.CreateClient(null);
        (await subscriber.PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(tripId, anglerId, TripsApiFactory.ServerNow), Ct)).EnsureSuccessStatusCode();

        // Act
        var response = await subscriber.PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(tripId, anglerId, TripsApiFactory.ServerNow), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
        _conditionsLookup.Verify(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()), Times.Once);
    }

    [Fact]
    public async Task TripStarted_Given_ConditionsIsUnavailable_Then_AnswersRetryAndTheTripStaysWithoutConditions()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var angler = _fixture.CreateClient(anglerId);
        var tripId = await StartTripAsync(angler, new LocationRequest(55.6761, 12.5683));
        _conditionsLookup.Setup(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()))
            .ThrowsAsync(new ConditionsUnavailableException("Conditions answered 503."));

        // Act
        var response = await _fixture.CreateClient(null).PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(tripId, anglerId, TripsApiFactory.ServerNow), Ct);

        // Assert
        var trip = await angler.GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Null(trip?.Conditions);
        });
        Assert.Equal("RETRY", await ReadStatusAsync(response));
    }

    private static async Task<Guid> StartTripAsync(HttpClient client, LocationRequest? location = null)
    {
        var response = await client.PostAsJsonAsync("/api/trips", new StartTripRequest("Reed bed", location), Ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(Ct);
    }

    private static async Task<string?> ReadStatusAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
}
