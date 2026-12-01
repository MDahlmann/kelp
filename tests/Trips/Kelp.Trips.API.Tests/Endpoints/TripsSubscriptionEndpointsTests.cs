using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Trips.API.Tests.Endpoints;

public class TripsSubscriptionEndpointsTests : IAsyncLifetime
{
    private readonly TripsApiFixture _fixture;

    public TripsSubscriptionEndpointsTests(TripsApiFixture fixture)
    {
        _fixture = fixture;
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

    private static async Task<Guid> StartTripAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/trips", new StartTripRequest("Reed bed", null), Ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(Ct);
    }

    private static async Task<string?> ReadStatusAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
}
