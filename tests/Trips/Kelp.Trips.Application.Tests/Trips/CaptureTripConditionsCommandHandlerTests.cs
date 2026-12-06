using Kelp.Trips.Application.Trips;
using Kelp.Trips.Domain.Trips;
using Moq;

namespace Kelp.Trips.Application.Tests.Trips;

public class CaptureTripConditionsCommandHandlerTests
{
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly Location StartLocation = new(55.6761, 12.5683);
    private static readonly Conditions Captured = new(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero));

    private readonly Mock<ITripRepository> _repository = new();
    private readonly Mock<IConditionsLookup> _conditionsLookup = new();
    private readonly CaptureTripConditionsCommandHandler _handler;

    public CaptureTripConditionsCommandHandlerTests()
    {
        _handler = new CaptureTripConditionsCommandHandler(_repository.Object, _conditionsLookup.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_ATripWithAStartLocation_Then_StoresTheConditionsForItsStartAndAddsThemToTheOutbox()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, "Old mill weir", StartLocation, StartedAt);
        _repository.Setup(r => r.GetByIdAsync(trip.Id)).ReturnsAsync(trip);
        _conditionsLookup.Setup(l => l.LookupAsync(StartLocation, StartedAt)).ReturnsAsync(Captured);

        // Act
        await _handler.HandleAsync(new CaptureTripConditionsCommand(trip.Id));

        // Assert
        Assert.Equal(Captured, trip.Conditions);
        _repository.Verify(r => r.AddToOutbox(new TripConditionsCapturedEvent(trip.Id, Captured)), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_ATripWithoutAStartLocation_Then_NeverAsksConditionsAndSavesNothing()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, "Old mill weir", null, StartedAt);
        _repository.Setup(r => r.GetByIdAsync(trip.Id)).ReturnsAsync(trip);

        // Act
        await _handler.HandleAsync(new CaptureTripConditionsCommand(trip.Id));

        // Assert
        Assert.Null(trip.Conditions);
        _conditionsLookup.Verify(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Given_ATripWithConditionsAlready_Then_NeverAsksConditionsAgainAndSavesNothing()
    {
        // Arrange
        var trip = Trip.Start(AnglerId, "Old mill weir", StartLocation, StartedAt);
        trip.RecordConditions(Captured);
        _repository.Setup(r => r.GetByIdAsync(trip.Id)).ReturnsAsync(trip);

        // Act
        await _handler.HandleAsync(new CaptureTripConditionsCommand(trip.Id));

        // Assert
        Assert.Equal(Captured, trip.Conditions);
        _conditionsLookup.Verify(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()), Times.Never);
        _repository.Verify(r => r.AddToOutbox(It.IsAny<TripConditionsCapturedEvent>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}
