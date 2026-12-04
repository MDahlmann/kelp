using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Domain.KnownTrips;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Catches.API.Tests.Endpoints;

public class CatchesSubscriptionEndpointsTests : IAsyncLifetime
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");

    private readonly CatchesApiFixture _fixture;

    public CatchesSubscriptionEndpointsTests(CatchesApiFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _fixture.ResetAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TripStarted_Given_ANewTrip_Then_AnswersSuccessAndItsOwnerCanLogACatch()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(TripId, AnglerId), Ct);

        // Assert
        var logged = await _fixture.CreateClient(AnglerId)
            .PostAsJsonAsync("/api/catches", new LogCatchRequest(TripId, "Pike", null, null, null, null, null), Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(HttpStatusCode.OK, logged.StatusCode);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task TripStarted_Given_TheSameEventDeliveredTwice_Then_AnswersSuccessAndKeepsOneKnownTrip()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverTripStartedAsync(TripId, AnglerId);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(TripId, AnglerId), Ct);

        // Assert
        await using var scope = _fixture.CreateScope();
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Single(_fixture.GetDbContext(scope).KnownTrips);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task TripStarted_Given_TheTripAlreadyFinished_Then_KeepsItFinished()
    {
        // Arrange
        await _fixture.CreateClient(null).DeliverTripStartedAsync(TripId, AnglerId);
        await using (var scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IKnownTripRepository>();
            (await repository.GetKnownTripAsync(TripId))!.Finish();
            await repository.SaveChangesAsync();
        }

        // Act
        await _fixture.CreateClient(null).DeliverTripStartedAsync(TripId, AnglerId);

        // Assert
        await using var readScope = _fixture.CreateScope();
        var knownTrip = await readScope.ServiceProvider.GetRequiredService<IKnownTripRepository>().GetKnownTripAsync(TripId);
        Assert.False(knownTrip?.IsActive);
    }

    [Fact]
    public async Task SaveChanges_Given_ADuplicateRacedPastTheCheck_Then_KeepsTheFirstKnownTripWithoutThrowing()
    {
        // Arrange
        await _fixture.CreateClient(null).DeliverTripStartedAsync(TripId, AnglerId);
        await using var scope = _fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IKnownTripRepository>();
        await repository.AddKnownTripAsync(KnownTrip.Started(TripId, Guid.NewGuid()));

        // Act
        await repository.SaveChangesAsync();

        // Assert
        await using var readScope = _fixture.CreateScope();
        var knownTrip = await readScope.ServiceProvider.GetRequiredService<IKnownTripRepository>().GetKnownTripAsync(TripId);
        Assert.Equal(AnglerId, knownTrip?.AnglerId);
    }

    [Fact]
    public async Task TripFinished_Given_AnActiveKnownTrip_Then_AnswersSuccessAndLoggingACatchReturnsStatus409()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverTripStartedAsync(TripId, AnglerId);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-finished", CloudEvents.TripFinished(TripId, AnglerId), Ct);

        // Assert
        var logged = await _fixture.CreateClient(AnglerId)
            .PostAsJsonAsync("/api/catches", new LogCatchRequest(TripId, "Pike", null, null, null, null, null), Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, logged.StatusCode);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task TripFinished_Given_TheSameEventDeliveredTwice_Then_AnswersSuccessAndKeepsOneFinishedKnownTrip()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverTripStartedAsync(TripId, AnglerId);
        await client.DeliverTripFinishedAsync(TripId, AnglerId);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-finished", CloudEvents.TripFinished(TripId, AnglerId), Ct);

        // Assert
        await using var scope = _fixture.CreateScope();
        var knownTrip = Assert.Single(_fixture.GetDbContext(scope).KnownTrips);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.False(knownTrip.IsActive);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task TripFinished_Given_NoTripStartedYet_Then_StoresTheTripAsFinished()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        await client.DeliverTripFinishedAsync(TripId, AnglerId);

        // Assert
        await using var scope = _fixture.CreateScope();
        var knownTrip = await scope.ServiceProvider.GetRequiredService<IKnownTripRepository>().GetKnownTripAsync(TripId);
        Assert.Multiple(() =>
        {
            Assert.Equal(AnglerId, knownTrip?.AnglerId);
            Assert.False(knownTrip?.IsActive);
        });
    }

    [Fact]
    public async Task TripStarted_Given_ItArrivesAfterTripFinished_Then_TheTripStaysFinishedAndLoggingACatchReturnsStatus409()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverTripFinishedAsync(TripId, AnglerId);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(TripId, AnglerId), Ct);

        // Assert
        var logged = await _fixture.CreateClient(AnglerId)
            .PostAsJsonAsync("/api/catches", new LogCatchRequest(TripId, "Pike", null, null, null, null, null), Ct);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, logged.StatusCode);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    private static async Task<string?> ReadStatusAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
}
