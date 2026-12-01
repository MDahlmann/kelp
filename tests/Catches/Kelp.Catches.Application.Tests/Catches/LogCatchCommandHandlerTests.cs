using Kelp.Catches.Application.Catches;
using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Domain;
using Kelp.Catches.Domain.Catches;
using Kelp.Catches.Domain.KnownTrips;
using Moq;

namespace Kelp.Catches.Application.Tests.Catches;

public class LogCatchCommandHandlerTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset ServerNow = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);

    private readonly Mock<ICatchRepository> _catchRepository = new();
    private readonly Mock<IKnownTripRepository> _knownTripRepository = new();
    private readonly Mock<ITripsLookup> _tripsLookup = new();
    private readonly Mock<TimeProvider> _timeProvider = new();
    private readonly LogCatchCommandHandler _handler;

    public LogCatchCommandHandlerTests()
    {
        _timeProvider.Setup(clock => clock.GetUtcNow()).Returns(ServerNow);
        _knownTripRepository.Setup(r => r.GetKnownTripAsync(TripId)).ReturnsAsync(KnownTrip.Started(TripId, AnglerId));
        _handler = new LogCatchCommandHandler(_catchRepository.Object, _knownTripRepository.Object, _tripsLookup.Object,
            _timeProvider.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_TheAnglersActiveTrip_Then_SavesTheCatchLoggedAtServerTime()
    {
        // Arrange
        Catch? added = null;
        _catchRepository.Setup(r => r.AddCatchAsync(It.IsAny<Catch>())).Callback<Catch>(c => added = c);
        var command = new LogCatchCommand(AnglerId, TripId, "RainbowTrout", 54.5m, 1.85m, "The deep bend",
            "Took a green streamer", new LocationRequest(55.6761, 12.5683));

        // Act
        var catchId = await _handler.HandleAsync(command);

        // Assert
        Assert.NotNull(added);
        Assert.Multiple(() =>
        {
            Assert.Equal(added.Id, catchId);
            Assert.Equal(TripId, added.TripId);
            Assert.Equal(AnglerId, added.AnglerId);
            Assert.Equal(Species.RainbowTrout, added.Species);
            Assert.Equal(54.5m, added.LengthCm);
            Assert.Equal(1.85m, added.WeightKg);
            Assert.Equal("The deep bend", added.SpotName);
            Assert.Equal("Took a green streamer", added.Note);
            Assert.Equal(new Location(55.6761, 12.5683), added.Location);
            Assert.Equal(ServerNow, added.LoggedAt);
        });
        _catchRepository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_TheAnglersActiveTrip_Then_AddsCatchLoggedToTheOutbox()
    {
        // Act
        var catchId = await _handler.HandleAsync(new LogCatchCommand(AnglerId, TripId, "RainbowTrout", 54.5m, 1.85m, "The deep bend", "A note", null));

        // Assert
        _catchRepository.Verify(r => r.AddToOutbox(
            new CatchLoggedEvent(catchId, TripId, AnglerId, "RainbowTrout", 54.5m, 1.85m, "The deep bend", ServerNow)), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_ServerClockFinerThanAMicrosecond_Then_CatchAndEventAgreeOnTheStoredTime()
    {
        // Arrange
        _timeProvider.Setup(clock => clock.GetUtcNow()).Returns(ServerNow.AddTicks(3_051_382));
        var stored = ServerNow.AddTicks(3_051_380);
        Catch? added = null;
        _catchRepository.Setup(r => r.AddCatchAsync(It.IsAny<Catch>())).Callback<Catch>(c => added = c);

        // Act
        var catchId = await _handler.HandleAsync(new LogCatchCommand(AnglerId, TripId, "Pike", null, null, null, null, null));

        // Assert
        Assert.NotNull(added);
        Assert.Equal(stored, added.LoggedAt);
        _catchRepository.Verify(r => r.AddToOutbox(new CatchLoggedEvent(catchId, TripId, AnglerId, "Pike", null, null, null, stored)), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_AnotherAnglersTrip_Then_ThrowForbiddenExceptionAndSavesNothing()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.HandleAsync(new LogCatchCommand(Guid.NewGuid(), TripId, "Pike", null, null, null, null, null)));
        AssertNothingSaved();
    }

    [Fact]
    public async Task HandleAsync_Given_AFinishedTrip_Then_ThrowConflictExceptionAndSavesNothing()
    {
        // Arrange
        var finished = KnownTrip.Started(TripId, AnglerId);
        finished.Finish();
        _knownTripRepository.Setup(r => r.GetKnownTripAsync(TripId)).ReturnsAsync(finished);

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() =>
            _handler.HandleAsync(new LogCatchCommand(AnglerId, TripId, "Pike", null, null, null, null, null)));
        AssertNothingSaved();
    }

    [Fact]
    public async Task HandleAsync_Given_ATripOnlyTripsKnows_Then_StoresTheTripAndLogsTheCatch()
    {
        // Arrange
        var newTripId = Guid.NewGuid();
        var fromTrips = KnownTrip.Started(newTripId, AnglerId);
        _tripsLookup.Setup(l => l.FindTripAsync(newTripId)).ReturnsAsync(fromTrips);

        // Act
        await _handler.HandleAsync(new LogCatchCommand(AnglerId, newTripId, "Pike", null, null, null, null, null));

        // Assert
        Assert.Multiple(() =>
        {
            _knownTripRepository.Verify(r => r.AddKnownTripAsync(fromTrips), Times.Once);
            _knownTripRepository.Verify(r => r.SaveChangesAsync(), Times.Once);
            _catchRepository.Verify(r => r.AddCatchAsync(It.Is<Catch>(c => c.TripId == newTripId)), Times.Once);
            _catchRepository.Verify(r => r.SaveChangesAsync(), Times.Once);
        });
    }

    [Fact]
    public async Task HandleAsync_Given_ATripInTheLocalCopy_Then_DoesNotAskTrips()
    {
        // Act
        await _handler.HandleAsync(new LogCatchCommand(AnglerId, TripId, "Pike", null, null, null, null, null));

        // Assert
        _tripsLookup.Verify(l => l.FindTripAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Given_ATripTripsDoesNotKnowEither_Then_ThrowKeyNotFoundExceptionAndSavesNothing()
    {
        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.HandleAsync(new LogCatchCommand(AnglerId, Guid.NewGuid(), "Pike", null, null, null, null, null)));
        AssertNothingSaved();
        AssertNoTripStored();
    }

    [Fact]
    public async Task HandleAsync_Given_TripsIsUnreachable_Then_ThrowTripsUnavailableExceptionAndSavesNothing()
    {
        // Arrange
        var newTripId = Guid.NewGuid();
        _tripsLookup.Setup(l => l.FindTripAsync(newTripId)).ThrowsAsync(new TripsUnavailableException("Trips is down."));

        // Act & Assert
        await Assert.ThrowsAsync<TripsUnavailableException>(() =>
            _handler.HandleAsync(new LogCatchCommand(AnglerId, newTripId, "Pike", null, null, null, null, null)));
        AssertNothingSaved();
        AssertNoTripStored();
    }

    [Fact]
    public async Task HandleAsync_Given_TripsAnswersWithAnotherAnglersTrip_Then_StoresTheTripAndThrowForbiddenException()
    {
        // Arrange
        var newTripId = Guid.NewGuid();
        var fromTrips = KnownTrip.Started(newTripId, Guid.NewGuid());
        _tripsLookup.Setup(l => l.FindTripAsync(newTripId)).ReturnsAsync(fromTrips);

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.HandleAsync(new LogCatchCommand(AnglerId, newTripId, "Pike", null, null, null, null, null)));
        Assert.Multiple(() =>
        {
            _knownTripRepository.Verify(r => r.AddKnownTripAsync(fromTrips), Times.Once);
            AssertNothingSaved();
        });
    }

    [Fact]
    public async Task HandleAsync_Given_AnUnknownSpecies_Then_ThrowDomainExceptionAndSavesNothing()
    {
        // Act & Assert
        await Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new LogCatchCommand(AnglerId, TripId, "Carp", null, null, null, null, null)));
        AssertNothingSaved();
    }

    private void AssertNoTripStored()
    {
        Assert.Multiple(() =>
        {
            _knownTripRepository.Verify(r => r.AddKnownTripAsync(It.IsAny<KnownTrip>()), Times.Never);
            _knownTripRepository.Verify(r => r.SaveChangesAsync(), Times.Never);
        });
    }

    private void AssertNothingSaved()
    {
        Assert.Multiple(() =>
        {
            _catchRepository.Verify(r => r.AddCatchAsync(It.IsAny<Catch>()), Times.Never);
            _catchRepository.Verify(r => r.AddToOutbox(It.IsAny<CatchLoggedEvent>()), Times.Never);
            _catchRepository.Verify(r => r.SaveChangesAsync(), Times.Never);
        });
    }
}
