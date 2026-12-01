using Kelp.Trips.Application.Trips;
using Kelp.Trips.Domain.Trips;
using Moq;

namespace Kelp.Trips.Application.Tests.Trips;

public class CountCatchCommandHandlerTests
{
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly Guid CatchId = Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    private readonly Mock<ITripRepository> _repository = new();
    private readonly CountCatchCommandHandler _handler;

    public CountCatchCommandHandlerTests()
    {
        _handler = new CountCatchCommandHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_ANewCatchOnAKnownTrip_Then_CountsItAndSaves()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);
        _repository.Setup(r => r.GetByIdAsync(trip.Id)).ReturnsAsync(trip);

        // Act
        await _handler.HandleAsync(new CountCatchCommand(trip.Id, CatchId));

        // Assert
        Assert.Equal(1, trip.CatchCount);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_ACatchAlreadyCounted_Then_SavesNothing()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, null, null, StartedAt);
        trip.CountCatch(CatchId);
        _repository.Setup(r => r.GetByIdAsync(trip.Id)).ReturnsAsync(trip);

        // Act
        await _handler.HandleAsync(new CountCatchCommand(trip.Id, CatchId));

        // Assert
        Assert.Equal(1, trip.CatchCount);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Given_ATripTripsDoesNotKnow_Then_ThrowKeyNotFoundExceptionAndSavesNothing()
    {
        // Arrange
        var tripId = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(tripId)).ReturnsAsync((Trip?)null);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _handler.HandleAsync(new CountCatchCommand(tripId, CatchId)));
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}
