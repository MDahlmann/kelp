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
        var page = Entries(FeedState.PageSize, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.PageSize, It.IsAny<CancellationToken>())).ReturnsAsync(page);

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
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.PageSize, It.IsAny<CancellationToken>()))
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
        var firstPage = Entries(FeedState.PageSize, newest: Morning);
        var olderPage = Entries(2, newest: Morning.AddDays(-1));
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.PageSize, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);
        _feedApi.Setup(api => api.GetFeedAsync(firstPage.Last().OccurredAt, FeedState.PageSize, It.IsAny<CancellationToken>())).ReturnsAsync(olderPage);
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
        var firstPage = Entries(FeedState.PageSize, newest: Morning);
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.PageSize, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);
        _feedApi.Setup(api => api.GetFeedAsync(firstPage.Last().OccurredAt, FeedState.PageSize, It.IsAny<CancellationToken>()))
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
        _feedApi.Setup(api => api.GetFeedAsync(null, FeedState.PageSize, It.IsAny<CancellationToken>())).ReturnsAsync(firstPage);

        // Act
        await _state.LoadOlderAsync(Ct);

        // Assert
        Assert.Equal(firstPage, _state.Entries);
    }

    // count TripStarted entries a minute apart, newest first.
    private static List<FeedEntryResponse> Entries(int count, DateTimeOffset newest)
        => Enumerable.Range(0, count)
            .Select(i => new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, newest.AddMinutes(-i), Guid.NewGuid(), null, null))
            .ToList();
}
