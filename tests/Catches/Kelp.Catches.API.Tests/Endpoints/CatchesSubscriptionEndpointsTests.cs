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

public class CatchesSubscriptionEndpointsTests : IAsyncLifetime
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");

    private static readonly Location CatchLocation = new(55.6761, 12.5683);
    private static readonly Conditions Captured = new(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero));
    private static readonly ConditionsResponse CapturedResponse = new(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero));

    private readonly CatchesApiFixture _fixture;
    private readonly Mock<IConditionsLookup> _conditionsLookup;

    public CatchesSubscriptionEndpointsTests(CatchesApiFixture fixture)
    {
        _fixture = fixture;
        _conditionsLookup = fixture.Factory.ConditionsLookup;
        _conditionsLookup.Reset();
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

    [Fact]
    public async Task CatchLogged_Given_ACatchWithALocation_Then_AnswersSuccessAndGetCatchesIncludesTheConditionsForWhenItWasLogged()
    {
        // Arrange
        var catchId = await LogCatchAsync(new LocationRequest(55.6761, 12.5683));
        _conditionsLookup.Setup(l => l.LookupAsync(CatchLocation, CatchesApiFactory.ServerNow)).ReturnsAsync(Captured);

        // Act
        var response = await DeliverCatchLoggedAsync(catchId);

        // Assert
        var loggedCatch = Assert.Single(await GetCatchesAsync());
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(CapturedResponse, loggedCatch.Conditions);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task CatchLogged_Given_ACatchWithALocation_Then_AddsCatchConditionsCapturedToTheOutbox()
    {
        // Arrange
        var catchId = await LogCatchAsync(new LocationRequest(55.6761, 12.5683));
        _conditionsLookup.Setup(l => l.LookupAsync(CatchLocation, CatchesApiFactory.ServerNow)).ReturnsAsync(Captured);

        // Act
        await DeliverCatchLoggedAsync(catchId);

        // Assert
        await using var scope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(scope).Set<OutboxMessage>().Where(m => m.Topic == "catch-conditions-captured").ToListAsync(Ct);
        var row = Assert.Single(rows);
        Assert.Multiple(() =>
        {
            Assert.Null(row.SentAt);
            Assert.Equal(
                new CatchConditionsCapturedEvent(catchId, Captured),
                JsonSerializer.Deserialize<CatchConditionsCapturedEvent>(row.Payload, KelpJson.SerializerOptions));
        });
    }

    [Fact]
    public async Task CatchLogged_Given_TwoCatchesOnTheTripAtDifferentPlaces_Then_EachGetsTheConditionsForItsOwnPlace()
    {
        // Arrange
        var upstream = new Conditions(9.1, 1.2, 90, 0, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero));
        var first = await LogCatchAsync(new LocationRequest(55.6761, 12.5683));
        var second = await LogCatchAsync(new LocationRequest(56.1, 10.2));
        _conditionsLookup.Setup(l => l.LookupAsync(CatchLocation, CatchesApiFactory.ServerNow)).ReturnsAsync(Captured);
        _conditionsLookup.Setup(l => l.LookupAsync(new Location(56.1, 10.2), CatchesApiFactory.ServerNow)).ReturnsAsync(upstream);

        // Act
        await DeliverCatchLoggedAsync(first);
        await DeliverCatchLoggedAsync(second);

        // Assert
        var catches = await GetCatchesAsync();
        Assert.Multiple(() =>
        {
            Assert.Equal(CapturedResponse, Assert.Single(catches, c => c.Id == first).Conditions);
            Assert.Equal(new ConditionsResponse(9.1, 1.2, 90, 0, upstream.ObservedAt), Assert.Single(catches, c => c.Id == second).Conditions);
        });
    }

    [Fact]
    public async Task CatchLogged_Given_ACatchWithoutALocation_Then_AnswersSuccessWithoutAskingConditions()
    {
        // Arrange
        var catchId = await LogCatchAsync(null);

        // Act
        var response = await DeliverCatchLoggedAsync(catchId);

        // Assert
        var loggedCatch = Assert.Single(await GetCatchesAsync());
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Null(loggedCatch.Conditions);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
        _conditionsLookup.Verify(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()), Times.Never);
    }

    [Fact]
    public async Task CatchLogged_Given_TheSameEventDeliveredTwice_Then_AnswersSuccessAndAsksConditionsOnce()
    {
        // Arrange
        var catchId = await LogCatchAsync(new LocationRequest(55.6761, 12.5683));
        _conditionsLookup.Setup(l => l.LookupAsync(CatchLocation, CatchesApiFactory.ServerNow)).ReturnsAsync(Captured);
        (await DeliverCatchLoggedAsync(catchId)).EnsureSuccessStatusCode();

        // Act
        var response = await DeliverCatchLoggedAsync(catchId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
        _conditionsLookup.Verify(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()), Times.Once);
    }

    [Fact]
    public async Task CatchLogged_Given_ConditionsIsUnavailable_Then_AnswersRetryAndTheCatchStaysWithoutConditions()
    {
        // Arrange
        var catchId = await LogCatchAsync(new LocationRequest(55.6761, 12.5683));
        _conditionsLookup.Setup(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()))
            .ThrowsAsync(new ConditionsUnavailableException("Conditions answered 503."));

        // Act
        var response = await DeliverCatchLoggedAsync(catchId);

        // Assert
        var loggedCatch = Assert.Single(await GetCatchesAsync());
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Null(loggedCatch.Conditions);
        });
        Assert.Equal("RETRY", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task CatchLogged_Given_AnUnknownCatch_Then_AnswersRetry()
    {
        // Act
        var response = await DeliverCatchLoggedAsync(Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("RETRY", await ReadStatusAsync(response));
    }

    // Logs a Catch on the known Trip, starting it the first time.
    private async Task<Guid> LogCatchAsync(LocationRequest? location)
    {
        await _fixture.CreateClient(null).DeliverTripStartedAsync(TripId, AnglerId);
        var response = await _fixture.CreateClient(AnglerId)
            .PostAsJsonAsync("/api/catches", new LogCatchRequest(TripId, "Pike", null, null, null, null, location), Ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(Ct);
    }

    private async Task<HttpResponseMessage> DeliverCatchLoggedAsync(Guid catchId)
        => await _fixture.CreateClient(null).PostAsync("/subscriptions/catch-logged",
            CloudEvents.CatchLogged(catchId, TripId, AnglerId, CatchesApiFactory.ServerNow), Ct);

    private async Task<List<CatchResponse>> GetCatchesAsync()
        => await _fixture.CreateClient(AnglerId).GetFromJsonAsync<List<CatchResponse>>($"/api/catches?tripId={TripId}", Ct) ?? [];

    private static async Task<string?> ReadStatusAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
}
