using System.Net;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Feed.API.Tests.Endpoints;

public class FeedEndpointsTests : IAsyncLifetime
{
    private static readonly Guid Jonas = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
    private static readonly Guid Sofie = Guid.Parse("0e7d4a91-3c52-4b8e-a6f0-91d2b7c3e845");
    private static readonly DateTimeOffset Morning = new(2026, 6, 14, 5, 0, 0, TimeSpan.Zero);

    private readonly FeedApiFixture _fixture;

    public FeedEndpointsTests(FeedApiFixture fixture)
    {
        _fixture = fixture;
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _fixture.ResetAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetFeed_Given_EventsArrivedOutOfOrder_Then_ListsNewestFirstByWhenTheTripStarted()
    {
        // Arrange
        var subscriber = _fixture.CreateClient(null);
        var early = Guid.NewGuid();
        var middle = Guid.NewGuid();
        var late = Guid.NewGuid();
        await subscriber.DeliverTripStartedAsync(late, Jonas, "Reed bed", Morning.AddHours(2));
        await subscriber.DeliverTripStartedAsync(early, Sofie, null, Morning);
        await subscriber.DeliverTripStartedAsync(middle, Sofie, "Old mill weir", Morning.AddHours(1));

        // Act
        var feed = await _fixture.CreateClient(Jonas).GetFeedAsync();

        // Assert
        Assert.Equal([late, middle, early], feed.Select(e => e.TripId));
    }

    [Fact]
    public async Task GetFeed_Given_CatchesAmongTripsStarted_Then_OrdersCatchesByWhenTheyWereLogged()
    {
        // Arrange
        var subscriber = _fixture.CreateClient(null);
        var jonasTrip = Guid.NewGuid();
        var sofieTrip = Guid.NewGuid();
        var firstCatch = Guid.NewGuid();
        var secondCatch = Guid.NewGuid();
        await subscriber.DeliverCatchLoggedAsync(secondCatch, jonasTrip, Jonas, "Perch", Morning.AddHours(3));
        await subscriber.DeliverTripStartedAsync(jonasTrip, Jonas, "Reed bed", Morning);
        await subscriber.DeliverTripStartedAsync(sofieTrip, Sofie, null, Morning.AddHours(2));
        await subscriber.DeliverCatchLoggedAsync(firstCatch, jonasTrip, Jonas, "Pike", Morning.AddHours(1));

        // Act
        var feed = await _fixture.CreateClient(Jonas).GetFeedAsync();

        // Assert
        Assert.Equal(
            [(FeedEntryKind.CatchLogged, secondCatch), (FeedEntryKind.TripStarted, (Guid?)null), (FeedEntryKind.CatchLogged, firstCatch), (FeedEntryKind.TripStarted, null)],
            feed.Select(e => (e.Kind, e.CatchId)));
        Assert.Equal([jonasTrip, sofieTrip, jonasTrip, jonasTrip], feed.Select(e => e.TripId));
    }

    [Fact]
    public async Task GetFeed_Given_Take_Then_ReturnsOnlyThatManyOfTheNewest()
    {
        // Arrange
        var trips = await DeliverTripsStartedHourlyAsync(3);

        // Act
        var feed = await _fixture.CreateClient(Jonas).GetFeedAsync("/api/feed?take=2");

        // Assert
        Assert.Equal([trips[2], trips[1]], feed.Select(e => e.TripId));
    }

    [Fact]
    public async Task GetFeed_Given_BeforeTheLastEntryOfAPage_Then_ReturnsTheNextOlderPage()
    {
        // Arrange
        var trips = await DeliverTripsStartedHourlyAsync(5);
        var client = _fixture.CreateClient(Jonas);
        var firstPage = await client.GetFeedAsync("/api/feed?take=2");

        // Act
        var secondPage = await client.GetFeedAsync($"/api/feed?take=2&before={Encode(firstPage[^1].OccurredAt)}");

        // Assert
        Assert.Equal([trips[2], trips[1]], secondPage.Select(e => e.TripId));
    }

    [Fact]
    public async Task GetFeed_Given_BeforeWithFractionalSeconds_Then_ExcludesTheEntryAtExactlyThatTime()
    {
        // Arrange
        var subscriber = _fixture.CreateClient(null);
        var startedAt = Morning.AddTicks(3_051_380);
        var older = Guid.NewGuid();
        await subscriber.DeliverTripStartedAsync(Guid.NewGuid(), Jonas, null, startedAt);
        await subscriber.DeliverTripStartedAsync(older, Sofie, null, startedAt.AddTicks(-10));

        // Act
        var feed = await _fixture.CreateClient(Jonas).GetFeedAsync($"/api/feed?before={Encode(startedAt)}");

        // Assert
        Assert.Equal([older], feed.Select(e => e.TripId));
    }

    [Fact]
    public async Task GetFeed_Given_NoEntries_Then_ReturnsAnEmptyList()
    {
        // Act
        var feed = await _fixture.CreateClient(Jonas).GetFeedAsync();

        // Assert
        Assert.Empty(feed);
    }

    [Fact]
    public async Task GetFeed_Given_NoAnglerHeader_Then_ReturnsStatus401()
    {
        // Arrange
        var client = _fixture.CreateClient(null);

        // Act
        var response = await client.GetAsync("/api/feed", Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // The round-trip format keeps the microseconds, and escaping keeps the offset's "+" from reading as a space.
    private static string Encode(DateTimeOffset value) => Uri.EscapeDataString(value.ToString("O"));

    // Trip i starts i hours after Morning, so the returned list is oldest first.
    private async Task<List<Guid>> DeliverTripsStartedHourlyAsync(int count)
    {
        var subscriber = _fixture.CreateClient(null);
        List<Guid> trips = [];
        for (var i = 0; i < count; i++)
        {
            var tripId = Guid.NewGuid();
            await subscriber.DeliverTripStartedAsync(tripId, Jonas, null, Morning.AddHours(i));
            trips.Add(tripId);
        }

        return trips;
    }
}
