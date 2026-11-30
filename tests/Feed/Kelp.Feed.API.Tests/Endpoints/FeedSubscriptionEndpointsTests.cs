using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Contracts.Models.FeedModels;
using Kelp.Feed.Domain.FeedEntries;
using Microsoft.Extensions.DependencyInjection;
using FeedEntryKind = Kelp.Feed.Contracts.Models.FeedModels.FeedEntryKind;

namespace Kelp.Feed.API.Tests.Endpoints;

public class FeedSubscriptionEndpointsTests : IAsyncLifetime
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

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
                new FeedEntryResponse(entry.Id, FeedEntryKind.TripStarted, AnglerId, StartedAt, TripId, null, "Old mill weir"),
                entry);
        });
        Assert.Equal("SUCCESS", await ReadStatusAsync(response));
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

    private static async Task<string?> ReadStatusAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
}
