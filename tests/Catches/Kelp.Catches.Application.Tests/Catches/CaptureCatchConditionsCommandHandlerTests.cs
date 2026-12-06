using Kelp.Catches.Application.Catches;
using Kelp.Catches.Domain.Catches;
using Moq;

namespace Kelp.Catches.Application.Tests.Catches;

public class CaptureCatchConditionsCommandHandlerTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset LoggedAt = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);
    private static readonly Location CatchLocation = new(55.6761, 12.5683);
    private static readonly Conditions Captured = new(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero));

    private readonly Mock<ICatchRepository> _repository = new();
    private readonly Mock<IConditionsLookup> _conditionsLookup = new();
    private readonly CaptureCatchConditionsCommandHandler _handler;

    public CaptureCatchConditionsCommandHandlerTests()
    {
        _handler = new CaptureCatchConditionsCommandHandler(_repository.Object, _conditionsLookup.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_ACatchWithALocation_Then_StoresTheConditionsForWhereAndWhenItWasLoggedAndAddsThemToTheOutbox()
    {
        // Arrange
        var loggedCatch = LogCatch(CatchLocation);
        _repository.Setup(r => r.GetByIdAsync(loggedCatch.Id)).ReturnsAsync(loggedCatch);
        _conditionsLookup.Setup(l => l.LookupAsync(CatchLocation, LoggedAt)).ReturnsAsync(Captured);

        // Act
        await _handler.HandleAsync(new CaptureCatchConditionsCommand(loggedCatch.Id));

        // Assert
        Assert.Equal(Captured, loggedCatch.Conditions);
        _repository.Verify(r => r.AddToOutbox(new CatchConditionsCapturedEvent(loggedCatch.Id, Captured)), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_ACatchWithoutALocation_Then_NeverAsksConditionsAndSavesNothing()
    {
        // Arrange
        var loggedCatch = LogCatch(null);
        _repository.Setup(r => r.GetByIdAsync(loggedCatch.Id)).ReturnsAsync(loggedCatch);

        // Act
        await _handler.HandleAsync(new CaptureCatchConditionsCommand(loggedCatch.Id));

        // Assert
        Assert.Null(loggedCatch.Conditions);
        _conditionsLookup.Verify(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Given_ACatchWithConditionsAlready_Then_NeverAsksConditionsAgainAndSavesNothing()
    {
        // Arrange
        var loggedCatch = LogCatch(CatchLocation);
        loggedCatch.RecordConditions(Captured);
        _repository.Setup(r => r.GetByIdAsync(loggedCatch.Id)).ReturnsAsync(loggedCatch);

        // Act
        await _handler.HandleAsync(new CaptureCatchConditionsCommand(loggedCatch.Id));

        // Assert
        Assert.Equal(Captured, loggedCatch.Conditions);
        _conditionsLookup.Verify(l => l.LookupAsync(It.IsAny<Location>(), It.IsAny<DateTimeOffset>()), Times.Never);
        _repository.Verify(r => r.AddToOutbox(It.IsAny<CatchConditionsCapturedEvent>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_Given_AnUnknownCatch_Then_ThrowKeyNotFoundException()
    {
        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _handler.HandleAsync(new CaptureCatchConditionsCommand(Guid.NewGuid())));
    }

    private static Catch LogCatch(Location? location)
        => Catch.Log(TripId, AnglerId, Species.Pike, null, null, null, null, location, LoggedAt);
}
