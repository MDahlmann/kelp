using Kelp.Client.Feed;
using Kelp.Client.RefitInterfaces;
using Kelp.Feed.Contracts.Models.FeedModels;
using Moq;

namespace Kelp.Client.Tests.Feed;

public class FeedStateTests
{
    private static readonly Guid Jonas = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
    private static readonly DateTimeOffset Morning = new(2026, 6, 14, 5, 0, 0, TimeSpan.Zero);

    private readonly Mock<IFeedApi> _feedApi = new();
    private readonly FeedState _state;

    public FeedStateTests()
    {
        _state = new FeedState(_feedApi.Object);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LoadFirstPageAsync_Given_AFullPage_Then_ShowsItAndOffersOlder()
    {
        // Arrange
        var page = Entries(FeedState.Take, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(page);

        // Act
        await _state.LoadFirstPageAsync(Ct);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(page, _state.Entries);
            Assert.True(_state.CanLoadOlder);
        });
    }

    [Fact]
    public async Task LoadFirstPageAsync_Given_LessThanAFullPage_Then_OffersNothingOlder()
    {
        // Arrange
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Entries(3, newest: Morning));

        // Act
        await _state.LoadFirstPageAsync(Ct);

        // Assert
        Assert.False(_state.CanLoadOlder);
    }

    [Fact]
    public async Task LoadOlderAsync_Given_AFirstPage_Then_AppendsTheEntriesBeforeItsOldest()
    {
        // Arrange
        var firstPage = Entries(FeedState.Take, newest: Morning);
        var olderPage = Entries(2, newest: Morning.AddDays(-1));
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);
        _feedApi.Setup(api => api.GetFeedAsync(firstPage.Last().OccurredAt, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(olderPage);
        await _state.LoadFirstPageAsync(Ct);

        // Act
        await _state.LoadOlderAsync(Ct);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal([.. firstPage, .. olderPage], _state.Entries);
            Assert.False(_state.CanLoadOlder);
        });
    }

    [Fact]
    public async Task LoadFirstPageAsync_Given_OlderPagesWereLoaded_Then_StartsOverFromTheNewest()
    {
        // Arrange
        var firstPage = Entries(FeedState.Take, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);
        _feedApi.Setup(api => api.GetFeedAsync(firstPage.Last().OccurredAt, FeedState.Take, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Entries(2, newest: Morning.AddDays(-1)));
        await _state.LoadFirstPageAsync(Ct);
        await _state.LoadOlderAsync(Ct);

        // Act
        await _state.LoadFirstPageAsync(Ct);

        // Assert
        Assert.Equal(firstPage, _state.Entries);
    }

    [Fact]
    public async Task LoadOlderAsync_Given_NothingLoadedYet_Then_LoadsTheFirstPage()
    {
        // Arrange
        var firstPage = Entries(2, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);

        // Act
        await _state.LoadOlderAsync(Ct);

        // Assert
        Assert.Equal(firstPage, _state.Entries);
    }

    [Fact]
    public async Task Upsert_Given_ANewEntryNewerThanEveryOther_Then_PutsItFirst()
    {
        // Arrange
        var page = Entries(3, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(page);
        await _state.LoadFirstPageAsync(Ct);
        var started = TripStarted(Morning.AddMinutes(5));

        // Act
        _state.Upsert(started);

        // Assert
        Assert.Equal([started, .. page], _state.Entries);
    }

    [Fact]
    public async Task Upsert_Given_ANewEntryBetweenTwoShown_Then_PlacesItByOccurredAt()
    {
        // Arrange
        var page = Entries(2, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(page);
        await _state.LoadFirstPageAsync(Ct);
        var started = TripStarted(Morning.AddSeconds(-30));

        // Act
        _state.Upsert(started);

        // Assert
        Assert.Equal([page[0], started, page[1]], _state.Entries);
    }

    [Fact]
    public async Task Upsert_Given_AChangedEntryForTheSameKindAndTrip_Then_UpdatesItInPlace()
    {
        // Arrange
        var page = Entries(3, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(page);
        await _state.LoadFirstPageAsync(Ct);
        var changed = page[1] with { SpotName = "Reed bed" };

        // Act
        _state.Upsert(changed);

        // Assert
        Assert.Equal([page[0], changed, page[2]], _state.Entries);
    }

    [Fact]
    public async Task Upsert_Given_TheSameEntryTwice_Then_ShowsItOnce()
    {
        // Arrange
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await _state.LoadFirstPageAsync(Ct);
        var started = TripStarted(Morning);
        _state.Upsert(started);

        // Act
        _state.Upsert(started);

        // Assert
        Assert.Equal([started], _state.Entries);
    }

    [Fact]
    public async Task Upsert_Given_AnotherCatchOnTheSameTrip_Then_AddsItAsItsOwnEntry()
    {
        // Arrange
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        await _state.LoadFirstPageAsync(Ct);
        var tripId = Guid.NewGuid();
        var pike = CatchLogged(tripId, Morning);
        _state.Upsert(pike);
        var perch = CatchLogged(tripId, Morning.AddMinutes(5));

        // Act
        _state.Upsert(perch);

        // Assert
        Assert.Equal([perch, pike], _state.Entries);
    }

    [Fact]
    public async Task Upsert_Given_ANewEntryOlderThanEveryShownWhileOlderPagesRemain_Then_LeavesItForLoadOlder()
    {
        // Arrange
        var page = Entries(FeedState.Take, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(page);
        await _state.LoadFirstPageAsync(Ct);

        // Act
        _state.Upsert(TripStarted(Morning.AddDays(-1)));

        // Assert
        Assert.Equal(page, _state.Entries);
    }

    [Fact]
    public async Task Upsert_Given_ANewEntryOlderThanEveryShownAndNothingOlder_Then_AddsItLast()
    {
        // Arrange
        var page = Entries(2, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(page);
        await _state.LoadFirstPageAsync(Ct);
        var started = TripStarted(Morning.AddDays(-1));

        // Act
        _state.Upsert(started);

        // Assert
        Assert.Equal([.. page, started], _state.Entries);
    }

    [Fact]
    public async Task LoadFirstPageAsync_Given_AnEntryPushedWhileThePageLoads_Then_KeepsIt()
    {
        // Arrange
        var page = Entries(2, newest: Morning);
        var response = new TaskCompletionSource<List<FeedEntryResponse>>();
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).Returns(response.Task);
        var loading = _state.LoadFirstPageAsync(Ct);
        // The page was read before this entry was saved, so it doesn't list it.
        var started = TripStarted(Morning.AddMinutes(5));
        _state.Upsert(started);

        // Act
        response.SetResult(page);
        await loading;

        // Assert
        Assert.Equal([started, .. page], _state.Entries);
    }

    [Fact]
    public async Task MergeFirstPageAsync_Given_EntriesAddedWhileDisconnected_Then_AddsThemWithoutDuplicatesAndKeepsOlderPages()
    {
        // Arrange
        var firstPage = Entries(FeedState.Take, newest: Morning);
        var olderPage = Entries(FeedState.Take, newest: Morning.AddDays(-1));
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);
        _feedApi.Setup(api => api.GetFeedAsync(firstPage.Last().OccurredAt, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(olderPage);
        await _state.LoadFirstPageAsync(Ct);
        await _state.LoadOlderAsync(Ct);
        var missed = Entries(2, newest: Morning.AddMinutes(10));
        var changed = firstPage[0] with { SpotName = "Reed bed" };
        List<FeedEntryResponse> reconnectPage = [.. missed, changed, .. firstPage.Skip(1).Take(FeedState.Take - 3)];
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(reconnectPage);

        // Act
        await _state.MergeFirstPageAsync(Ct);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal([.. missed, changed, .. firstPage.Skip(1), .. olderPage], _state.Entries);
            Assert.True(_state.CanLoadOlder);
        });
    }

    [Fact]
    public async Task MergeFirstPageAsync_Given_MoreThanAPageAddedWhileDisconnected_Then_StartsOverFromTheNewestPage()
    {
        // Arrange
        var firstPage = Entries(3, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);
        await _state.LoadFirstPageAsync(Ct);
        // A full page, all newer than anything shown: what lies between it and the shown entries is unknown.
        var reconnectPage = Entries(FeedState.Take, newest: Morning.AddHours(2));
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.Take, It.IsAny<CancellationToken>())).ReturnsAsync(reconnectPage);

        // Act
        await _state.MergeFirstPageAsync(Ct);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(reconnectPage, _state.Entries);
            Assert.True(_state.CanLoadOlder);
        });
    }

    // count TripStarted entries a minute apart, newest first.
    private static List<FeedEntryResponse> Entries(int count, DateTimeOffset newest)
        => Enumerable.Range(0, count)
            .Select(i => new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, newest.AddMinutes(-i), Guid.NewGuid(), null, null, null, null, null, null, null, null))
            .ToList();

    private static FeedEntryResponse CatchLogged(Guid tripId, DateTimeOffset loggedAt)
        => new(Guid.NewGuid(), FeedEntryKind.CatchLogged, Jonas, loggedAt, tripId, Guid.NewGuid(), null, "Pike", null, null, null, null, null);

    private static FeedEntryResponse TripStarted(DateTimeOffset startedAt, Guid? tripId = null)
        => new(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, startedAt, tripId ?? Guid.NewGuid(), null, "Old mill weir", null, null, null, null, null, null);
}
