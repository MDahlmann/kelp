using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Kelp.Trips.Domain.Trips;
using Moq;

namespace Kelp.Trips.Application.Tests.Trips;

public class StartTripCommandHandlerTests
{
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset ServerNow = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    private readonly Mock<ITripRepository> _repository = new();
    private readonly Mock<TimeProvider> _timeProvider = new();
    private readonly StartTripCommandHandler _handler;

    public StartTripCommandHandlerTests()
    {
        _timeProvider.Setup(clock => clock.GetUtcNow()).Returns(ServerNow);
        _handler = new StartTripCommandHandler(_repository.Object, _timeProvider.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_NoActiveTrip_Then_SavesTheTripStartedAtServerTime()
    {
        // Arrange
        Trip? added = null;
        _repository.Setup(r => r.AddTripAsync(It.IsAny<Trip>())).Callback<Trip>(trip => added = trip);
        var command = new StartTripCommand(AnglerId, "Old mill weir", new LocationRequest(55.6761, 12.5683));

        // Act
        var tripId = await _handler.HandleAsync(command);

        // Assert
        Assert.NotNull(added);
        Assert.Multiple(() =>
        {
            Assert.Equal(added.Id, tripId);
            Assert.Equal(AnglerId, added.AnglerId);
            Assert.Equal("Old mill weir", added.SpotName);
            Assert.Equal(new Location(55.6761, 12.5683), added.StartLocation);
            Assert.Equal(ServerNow, added.StartedAt);
            Assert.True(added.IsActive);
        });
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_NoActiveTrip_Then_AddsTripStartedToTheOutbox()
    {
        // Arrange
        var command = new StartTripCommand(AnglerId, "Old mill weir", null);

        // Act
        var tripId = await _handler.HandleAsync(command);

        // Assert
        _repository.Verify(r => r.AddToOutbox(new TripStartedEvent(tripId, AnglerId, "Old mill weir", ServerNow)), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_ServerClockFinerThanAMicrosecond_Then_TripAndEventAgreeOnTheStoredStartTime()
    {
        // Arrange
        var clockWithTicks = new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero).AddTicks(3_051_382);
        var stored = new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero).AddTicks(3_051_380);
        _timeProvider.Setup(clock => clock.GetUtcNow()).Returns(clockWithTicks);
        Trip? added = null;
        _repository.Setup(r => r.AddTripAsync(It.IsAny<Trip>())).Callback<Trip>(trip => added = trip);

        // Act
        var tripId = await _handler.HandleAsync(new StartTripCommand(AnglerId, null, null));

        // Assert
        Assert.NotNull(added);
        Assert.Equal(stored, added.StartedAt);
        _repository.Verify(r => r.AddToOutbox(new TripStartedEvent(tripId, AnglerId, null, stored)), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_NoLocation_Then_SavesTheTripWithoutOne()
    {
        // Arrange
        Trip? added = null;
        _repository.Setup(r => r.AddTripAsync(It.IsAny<Trip>())).Callback<Trip>(trip => added = trip);

        // Act
        await _handler.HandleAsync(new StartTripCommand(AnglerId, null, null));

        // Assert
        Assert.NotNull(added);
        Assert.Null(added.StartLocation);
    }

    [Fact]
    public async Task HandleAsync_Given_AnglerAlreadyHasAnActiveTrip_Then_ThrowConflictExceptionAndSavesNothing()
    {
        // Arrange
        _repository.Setup(r => r.HasActiveTripAsync(AnglerId)).ReturnsAsync(true);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => _handler.HandleAsync(new StartTripCommand(AnglerId, null, null)));
        Assert.Multiple(() =>
        {
            _repository.Verify(r => r.AddTripAsync(It.IsAny<Trip>()), Times.Never);
            _repository.Verify(r => r.AddToOutbox(It.IsAny<TripStartedEvent>()), Times.Never);
            _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
        });
    }
}
