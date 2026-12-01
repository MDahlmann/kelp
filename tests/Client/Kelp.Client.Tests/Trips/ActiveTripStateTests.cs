using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Tests.Browser;
using Kelp.Client.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Moq;

namespace Kelp.Client.Tests.Trips;

public class ActiveTripStateTests
{
    private static readonly AnglerViewModel Jonas = new(Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13"), "Jonas");
    private static readonly Guid TripId = Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    private readonly Mock<ITripsApi> _tripsApi = new();
    private readonly ImmediateTimeProvider _clock = new();
    private readonly SelectedAnglerState _selectedAngler = new(new InMemoryBrowserStorage(), new AnglerDirectory([Jonas]));
    private readonly ActiveTripState _state;

    public ActiveTripStateTests()
    {
        _state = new ActiveTripState(_tripsApi.Object, _selectedAngler, _clock);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RefreshAfterCatchLoggedAsync_Given_TripsCountsTheCatchAfterTwoMoreReads_Then_ShowsTheNewCount()
    {
        // Arrange
        await _selectedAngler.SelectAsync(Jonas);
        _tripsApi.SetupSequence(api => api.GetActiveTripsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Trip(catchCount: 1)])
            .ReturnsAsync([Trip(catchCount: 1)])
            .ReturnsAsync([Trip(catchCount: 1)])
            .ReturnsAsync([Trip(catchCount: 2)]);
        await _state.RefreshAsync(Ct);

        // Act
        await _state.RefreshAfterCatchLoggedAsync(Ct);

        // Assert
        Assert.Equal(2, _state.Trip?.CatchCount);
        _tripsApi.Verify(api => api.GetActiveTripsAsync(It.IsAny<CancellationToken>()), Times.Exactly(4));
    }

    [Fact]
    public async Task RefreshAfterCatchLoggedAsync_Given_TheCountAlreadyWentUp_Then_ReadsOnce()
    {
        // Arrange
        await _selectedAngler.SelectAsync(Jonas);
        _tripsApi.SetupSequence(api => api.GetActiveTripsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Trip(catchCount: 0)])
            .ReturnsAsync([Trip(catchCount: 1)]);
        await _state.RefreshAsync(Ct);

        // Act
        await _state.RefreshAfterCatchLoggedAsync(Ct);

        // Assert
        Assert.Equal(1, _state.Trip?.CatchCount);
        Assert.Equal(0, _clock.DelaysRequested);
    }

    [Fact]
    public async Task RefreshAfterCatchLoggedAsync_Given_TheCountNeverGoesUp_Then_GivesUpAfterTheLastAttempt()
    {
        // Arrange
        await _selectedAngler.SelectAsync(Jonas);
        _tripsApi.Setup(api => api.GetActiveTripsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([Trip(catchCount: 0)]);
        await _state.RefreshAsync(Ct);

        // Act
        await _state.RefreshAfterCatchLoggedAsync(Ct);

        // Assert: the read in Arrange, the first read after the Catch, then every retry.
        Assert.Equal(0, _state.Trip?.CatchCount);
        _tripsApi.Verify(api => api.GetActiveTripsAsync(It.IsAny<CancellationToken>()), Times.Exactly(2 + ActiveTripState.CatchCountAttempts));
    }

    [Fact]
    public async Task RefreshAfterCatchLoggedAsync_Given_TheTripIsNoLongerActive_Then_StopsReading()
    {
        // Arrange
        await _selectedAngler.SelectAsync(Jonas);
        _tripsApi.SetupSequence(api => api.GetActiveTripsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([Trip(catchCount: 0)])
            .ReturnsAsync([]);
        await _state.RefreshAsync(Ct);

        // Act
        await _state.RefreshAfterCatchLoggedAsync(Ct);

        // Assert
        Assert.Null(_state.Trip);
        _tripsApi.Verify(api => api.GetActiveTripsAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private static ActiveTripResponse Trip(int catchCount) => new(Jonas.Id, TripId, "Reed bed", StartedAt, catchCount);

    /// <summary>A clock whose delays end at once, so the tests don't wait between reads. It counts the delays.</summary>
    private class ImmediateTimeProvider : TimeProvider
    {
        private int _delaysRequested;

        public int DelaysRequested => _delaysRequested;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            Interlocked.Increment(ref _delaysRequested);
            // Fired off the calling thread, because Task.Delay expects the timer to exist before its callback runs.
            _ = Task.Run(() => callback(state));
            return new NoTimer();
        }

        private class NoTimer : ITimer
        {
            public bool Change(TimeSpan dueTime, TimeSpan period) => true;
            public void Dispose() { }
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
