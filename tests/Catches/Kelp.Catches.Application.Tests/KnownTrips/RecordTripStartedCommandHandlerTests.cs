using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Domain.KnownTrips;
using Moq;

namespace Kelp.Catches.Application.Tests.KnownTrips;

public class RecordTripStartedCommandHandlerTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");

    private readonly Mock<IKnownTripRepository> _repository = new();
    private readonly RecordTripStartedCommandHandler _handler;

    public RecordTripStartedCommandHandlerTests()
    {
        _handler = new RecordTripStartedCommandHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_ANewTrip_Then_SavesItAsAnActiveKnownTrip()
    {
        // Arrange
        KnownTrip? added = null;
        _repository.Setup(r => r.AddKnownTripAsync(It.IsAny<KnownTrip>())).Callback<KnownTrip>(k => added = k);

        // Act
        await _handler.HandleAsync(new RecordTripStartedCommand(TripId, AnglerId));

        // Assert
        Assert.NotNull(added);
        Assert.Multiple(() =>
        {
            Assert.Equal(TripId, added.TripId);
            Assert.Equal(AnglerId, added.AnglerId);
            Assert.True(added.IsActive);
        });
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_TheTripIsAlreadyKnown_Then_SavesNothing()
    {
        // Arrange
        var finished = KnownTrip.Started(TripId, AnglerId);
        finished.Finish();
        _repository.Setup(r => r.GetKnownTripAsync(TripId)).ReturnsAsync(finished);

        // Act
        await _handler.HandleAsync(new RecordTripStartedCommand(TripId, AnglerId));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.False(finished.IsActive);
            _repository.Verify(r => r.AddKnownTripAsync(It.IsAny<KnownTrip>()), Times.Never);
            _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
        });
    }
}
