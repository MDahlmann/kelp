using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Domain.KnownTrips;
using Moq;

namespace Kelp.Catches.Application.Tests.KnownTrips;

public class RecordTripFinishedCommandHandlerTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");

    private readonly Mock<IKnownTripRepository> _repository = new();
    private readonly RecordTripFinishedCommandHandler _handler;

    public RecordTripFinishedCommandHandlerTests()
    {
        _handler = new RecordTripFinishedCommandHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_AnActiveKnownTrip_Then_FinishesItAndSaves()
    {
        // Arrange
        var knownTrip = KnownTrip.Started(TripId, AnglerId);
        _repository.Setup(r => r.GetKnownTripAsync(TripId)).ReturnsAsync(knownTrip);

        // Act
        await _handler.HandleAsync(new RecordTripFinishedCommand(TripId, AnglerId));

        // Assert
        Assert.False(knownTrip.IsActive);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_AnUnknownTrip_Then_SavesItAsAFinishedKnownTrip()
    {
        // Arrange
        KnownTrip? added = null;
        _repository.Setup(r => r.AddKnownTripAsync(It.IsAny<KnownTrip>())).Callback<KnownTrip>(k => added = k);

        // Act
        await _handler.HandleAsync(new RecordTripFinishedCommand(TripId, AnglerId));

        // Assert
        Assert.NotNull(added);
        Assert.Multiple(() =>
        {
            Assert.Equal(TripId, added.TripId);
            Assert.Equal(AnglerId, added.AnglerId);
            Assert.False(added.IsActive);
        });
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_ATripStartedRacedInBeforeTheInsert_Then_FinishesTheCopyItStored()
    {
        // Arrange
        var racedIn = KnownTrip.Started(TripId, AnglerId);
        _repository.SetupSequence(r => r.GetKnownTripAsync(TripId))
            .ReturnsAsync((KnownTrip?)null)
            .ReturnsAsync(racedIn);

        // Act
        await _handler.HandleAsync(new RecordTripFinishedCommand(TripId, AnglerId));

        // Assert
        Assert.False(racedIn.IsActive);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task HandleAsync_Given_TheTripIsAlreadyFinished_Then_SavesNothing()
    {
        // Arrange
        _repository.Setup(r => r.GetKnownTripAsync(TripId)).ReturnsAsync(KnownTrip.Finished(TripId, AnglerId));

        // Act
        await _handler.HandleAsync(new RecordTripFinishedCommand(TripId, AnglerId));

        // Assert
        Assert.Multiple(() =>
        {
            _repository.Verify(r => r.AddKnownTripAsync(It.IsAny<KnownTrip>()), Times.Never);
            _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
        });
    }
}
