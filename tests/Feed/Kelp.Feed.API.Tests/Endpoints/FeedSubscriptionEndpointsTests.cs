using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Contracts.Models.FeedModels;
using Kelp.Feed.Domain.FeedEntries;
using Kelp.ServiceDefaults.Dapr;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using FeedEntryKind = Kelp.Feed.Contracts.Models.FeedModels.FeedEntryKind;

namespace Kelp.Feed.API.Tests.Endpoints;

public class FeedSubscriptionEndpointsTests : IAsyncLifetime
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly Guid CatchId = Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e");
    private static readonly DateTimeOffset LoggedAt = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);
    private static readonly DateTimeOffset FinishedAt = new(2026, 6, 14, 9, 47, 5, TimeSpan.Zero);

    private readonly FeedApiFixture _fixture;

    public FeedSubscriptionEndpointsTests(FeedApiFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _fixture.ResetAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TripStarted_Given_ANewTrip_Then_AnswersSuccessAndTheFeedListsItsEntry()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(TripId, AnglerId, "Old mill weir", StartedAt), Ct);

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(
                new FeedEntryResponse(entry.Id, FeedEntryKind.TripStarted, AnglerId, StartedAt, TripId, null, "Old mill weir", null, null, null, null, null, null),
                entry);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task TripStarted_Given_ANewTrip_Then_WritesTheEntryToTheOutboxAsFeedEntryUpserted()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        await client.DeliverTripStartedAsync(TripId, AnglerId, "Old mill weir", StartedAt);

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Equal([entry], await ReadUpsertedEntriesAsync());
    }

    [Fact]
    public async Task TripStarted_Given_TheSameEventDeliveredTwice_Then_WritesOneFeedEntryUpserted()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverTripStartedAsync(TripId, AnglerId, "Old mill weir", StartedAt);

        // Act
        await client.DeliverTripStartedAsync(TripId, AnglerId, "Old mill weir", StartedAt);

        // Assert
        Assert.Single(await ReadUpsertedEntriesAsync());
    }

    [Fact]
    public async Task TripStarted_Given_NoSpotName_Then_TheEntryHasNone()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        await client.DeliverTripStartedAsync(TripId, AnglerId, null, StartedAt);

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Null(entry.SpotName);
    }

    [Fact]
    public async Task TripStarted_Given_TheSameEventDeliveredTwice_Then_AnswersSuccessAndKeepsOneEntry()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverTripStartedAsync(TripId, AnglerId, "Old mill weir", StartedAt);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(TripId, AnglerId, "Old mill weir", StartedAt), Ct);

        // Assert
        var feed = await _fixture.CreateClient(AnglerId).GetFeedAsync();
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Single(feed);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task SaveChanges_Given_ADuplicateRacedPastTheCheck_Then_KeepsTheFirstEntryWithoutThrowing()
    {
        // Arrange
        await _fixture.CreateClient(null).DeliverTripStartedAsync(TripId, AnglerId, "Old mill weir", StartedAt);
        await using var scope = _fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFeedEntryRepository>();
        await repository.AddEntryAsync(FeedEntry.TripStarted(TripId, AnglerId, "Reed bed", StartedAt));

        // Act
        await repository.SaveChangesAsync();

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Equal("Old mill weir", entry.SpotName);
    }

    [Fact]
    public async Task SaveChanges_Given_ADuplicateRacedPastTheCheck_Then_WritesNoSecondFeedEntryUpserted()
    {
        // Arrange
        await _fixture.CreateClient(null).DeliverTripStartedAsync(TripId, AnglerId, "Old mill weir", StartedAt);
        await using var scope = _fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFeedEntryRepository>();
        var racingEntry = FeedEntry.TripStarted(TripId, AnglerId, "Reed bed", StartedAt);
        await repository.AddEntryAsync(racingEntry);
        repository.AddToOutbox(FeedEntryUpsertedEvent.From(racingEntry));

        // Act
        await repository.SaveChangesAsync();

        // Assert
        var upserted = Assert.Single(await ReadUpsertedEntriesAsync());
        Assert.Equal("Old mill weir", upserted.SpotName);
    }

    [Fact]
    public async Task CatchLogged_Given_ANewCatch_Then_AnswersSuccessAndTheFeedListsItsEntry()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        var response = await client.PostAsync(
            "/subscriptions/catch-logged",
            CloudEvents.CatchLogged(CatchId, TripId, AnglerId, "Pike", 54.5m, 1.85m, "Reed bed", LoggedAt),
            Ct);

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(
                new FeedEntryResponse(entry.Id, FeedEntryKind.CatchLogged, AnglerId, LoggedAt, TripId, CatchId, "Reed bed", "Pike", 54.5m, 1.85m, null, null, null),
                entry);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task CatchLogged_Given_TheSameEventDeliveredTwice_Then_AnswersSuccessAndKeepsOneEntry()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverCatchLoggedAsync(CatchId, TripId, AnglerId, "Pike", LoggedAt);

        // Act
        var response = await client.PostAsync(
            "/subscriptions/catch-logged",
            CloudEvents.CatchLogged(CatchId, TripId, AnglerId, "Pike", null, null, null, LoggedAt),
            Ct);

        // Assert
        var feed = await _fixture.CreateClient(AnglerId).GetFeedAsync();
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Single(feed);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task CatchLogged_Given_ANewCatch_Then_WritesTheEntryToTheOutboxAsFeedEntryUpserted()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        await client.PostAsync(
            "/subscriptions/catch-logged",
            CloudEvents.CatchLogged(CatchId, TripId, AnglerId, "Pike", 54.5m, 1.85m, "Reed bed", LoggedAt),
            Ct);

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Equal([entry], await ReadUpsertedEntriesAsync());
    }

    [Fact]
    public async Task CatchLogged_Given_TheSameEventDeliveredTwice_Then_WritesOneFeedEntryUpserted()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverCatchLoggedAsync(CatchId, TripId, AnglerId, "Pike", LoggedAt);

        // Act
        await client.DeliverCatchLoggedAsync(CatchId, TripId, AnglerId, "Pike", LoggedAt);

        // Assert
        Assert.Single(await ReadUpsertedEntriesAsync());
    }

    [Fact]
    public async Task CatchLogged_Given_TwoCatchesOnOneTrip_Then_TheFeedListsBoth()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverCatchLoggedAsync(CatchId, TripId, AnglerId, "Pike", LoggedAt);

        // Act
        await client.DeliverCatchLoggedAsync(Guid.NewGuid(), TripId, AnglerId, "Perch", LoggedAt.AddMinutes(5));

        // Assert
        var feed = await _fixture.CreateClient(AnglerId).GetFeedAsync();
        Assert.Equal(["Perch", "Pike"], feed.Select(e => e.Species));
    }

    [Fact]
    public async Task SaveChanges_Given_ADuplicateCatchRacedPastTheCheck_Then_KeepsTheFirstEntryWithoutThrowing()
    {
        // Arrange
        await _fixture.CreateClient(null).DeliverCatchLoggedAsync(CatchId, TripId, AnglerId, "Pike", LoggedAt);
        await using var scope = _fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFeedEntryRepository>();
        await repository.AddEntryAsync(FeedEntry.CatchLogged(CatchId, TripId, AnglerId, "Perch", null, null, null, LoggedAt));

        // Act
        await repository.SaveChangesAsync();

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Equal("Pike", entry.Species);
    }

    [Fact]
    public async Task TripFinished_Given_AFinishedTrip_Then_AnswersSuccessAndTheFeedListsItsEntryWithCountAndDuration()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-finished", CloudEvents.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, 3), Ct);

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(
                new FeedEntryResponse(entry.Id, FeedEntryKind.TripFinished, AnglerId, FinishedAt, TripId, null, null, null, null, null, StartedAt, FinishedAt, 3),
                entry);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task TripFinished_Given_TheSameEventDeliveredTwice_Then_AnswersSuccessAndKeepsOneEntry()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.PostAsync("/subscriptions/trip-finished", CloudEvents.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, 3), Ct);

        // Act
        var response = await client.PostAsync("/subscriptions/trip-finished", CloudEvents.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, 3), Ct);

        // Assert
        var feed = await _fixture.CreateClient(AnglerId).GetFeedAsync();
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Single(feed);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
    }

    [Fact]
    public async Task TripFinished_Given_AFinishedTrip_Then_WritesTheEntryToTheOutboxAsFeedEntryUpserted()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        await client.DeliverTripFinishedAsync(TripId, AnglerId, StartedAt, FinishedAt, 3);

        // Assert
        var entry = Assert.Single(await _fixture.CreateClient(AnglerId).GetFeedAsync());
        Assert.Equal([entry], await ReadUpsertedEntriesAsync());
    }

    [Fact]
    public async Task TripFinished_Given_TheSameEventDeliveredTwice_Then_WritesOneFeedEntryUpserted()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverTripFinishedAsync(TripId, AnglerId, StartedAt, FinishedAt, 3);

        // Act
        await client.DeliverTripFinishedAsync(TripId, AnglerId, StartedAt, FinishedAt, 3);

        // Assert
        Assert.Single(await ReadUpsertedEntriesAsync());
    }

    [Fact]
    public async Task TripFinished_Given_TheTripsStartedEntry_Then_TheFeedListsBothNewestFirst()
    {
        // Arrange
        var client = _fixture.CreateClient(null);
        await client.DeliverTripStartedAsync(TripId, AnglerId, "Old mill weir", StartedAt);

        // Act
        await client.PostAsync("/subscriptions/trip-finished", CloudEvents.TripFinished(TripId, AnglerId, StartedAt, FinishedAt, 3), Ct);

        // Assert
        var feed = await _fixture.CreateClient(AnglerId).GetFeedAsync();
        Assert.Equal([FeedEntryKind.TripFinished, FeedEntryKind.TripStarted], feed.Select(e => e.Kind));
    }

    // Every feed-entry-upserted row in the outbox, oldest first, read back as the entry it carries.
    private async Task<List<FeedEntryResponse>> ReadUpsertedEntriesAsync()
    {
        await using var scope = _fixture.CreateScope();
        var rows = await _fixture.GetDbContext(scope).Set<OutboxMessage>()
            .Where(m => m.Topic == "feed-entry-upserted")
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(Ct);
        return rows.Select(m => JsonSerializer.Deserialize<FeedEntryResponse>(m.Payload, KelpJson.SerializerOptions)!).ToList();
    }

    private static async Task<string?> ReadStatusAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
}
