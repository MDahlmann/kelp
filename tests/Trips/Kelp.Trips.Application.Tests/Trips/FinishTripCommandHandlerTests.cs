using Kelp.Trips.Application.Trips;
using Kelp.Trips.Domain.Trips;
using Moq;

namespace Kelp.Trips.Application.Tests.Trips;

public class FinishTripCommandHandlerTests
{
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly DateTimeOffset ServerNow = new(2026, 6, 14, 9, 47, 5, TimeSpan.Zero);

    private readonly Mock<ITripRepository> _repository = new();
    private readonly Mock<TimeProvider> _timeProvider = new();
    private readonly FinishTripCommandHandler _handler;

    public FinishTripCommandHandlerTests()
    {
        _timeProvider.Setup(clock => clock.GetUtcNow()).Returns(ServerNow);
        _handler = new FinishTripCommandHandler(_repository.Object, _timeProvider.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_TheOwnersActiveTrip_Then_FinishesItAtServerTimeAndSaves()
    {
        // Arrange
        var trip = StoredTrip();

        // Act
        await _handler.HandleAsync(new FinishTripCommand(trip.Id, AnglerId));

        // Assert
        Assert.Equal(ServerNow, trip.FinishedAt);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_TheOwnersActiveTrip_Then_AddsTripFinishedWithTheCatchCountToTheOutbox()
    {
        // Arrange
        var trip = StoredTrip();
        trip.CountCatch(Guid.NewGuid());
        trip.CountCatch(Guid.NewGuid());

        // Act
        await _handler.HandleAsync(new FinishTripCommand(trip.Id, AnglerId));

        // Assert
        _repository.Verify(r => r.AddToOutbox(new TripFinishedEvent(trip.Id, AnglerId, StartedAt, ServerNow, 2)), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_ServerClockFinerThanAMicrosecond_Then_TripAndEventAgreeOnTheStoredFinishTime()
    {
        // Arrange
        var trip = StoredTrip();
        _timeProvider.Setup(clock => clock.GetUtcNow()).Returns(ServerNow.AddTicks(3_051_382));
        var stored = ServerNow.AddTicks(3_051_380);

        // Act
        await _handler.HandleAsync(new FinishTripCommand(trip.Id, AnglerId));

        // Assert
        Assert.Equal(stored, trip.FinishedAt);
        _repository.Verify(r => r.AddToOutbox(new TripFinishedEvent(trip.Id, AnglerId, StartedAt, stored, 0)), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_AnUnknownTrip_Then_ThrowKeyNotFoundException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _handler.HandleAsync(new FinishTripCommand(Guid.NewGuid(), AnglerId)));
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Given_AnotherAnglersTrip_Then_ThrowForbiddenExceptionAndSavesNothing()
    {
        // Arrange
        var trip = StoredTrip();

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() => _handler.HandleAsync(new FinishTripCommand(trip.Id, Guid.NewGuid())));
        Assert.Multiple(() =>
        {
            Assert.True(trip.IsActive);
            _repository.Verify(r => r.AddToOutbox(It.IsAny<TripFinishedEvent>()), Times.Never);
            _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
        });
    }

    [Fact]
    public async Task HandleAsync_Given_AFinishedTrip_Then_ThrowConflictExceptionAndSavesNothing()
    {
        // Arrange
        var trip = StoredTrip();
        var firstFinish = new DateTimeOffset(2026, 6, 14, 8, 0, 0, TimeSpan.Zero);
        trip.Finish(firstFinish);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => _handler.HandleAsync(new FinishTripCommand(trip.Id, AnglerId)));
        Assert.Multiple(() =>
        {
            Assert.Equal(firstFinish, trip.FinishedAt);
            _repository.Verify(r => r.AddToOutbox(It.IsAny<TripFinishedEvent>()), Times.Never);
            _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
        });
    }

    private Trip StoredTrip()
    {
        var trip = Trip.Start(AnglerId, "Old mill weir", null, StartedAt);
        _repository.Setup(r => r.GetByIdAsync(trip.Id)).ReturnsAsync(trip);
        return trip;
    }
}
