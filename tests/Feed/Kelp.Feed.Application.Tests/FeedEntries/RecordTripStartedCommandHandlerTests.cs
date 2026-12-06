using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Domain.FeedEntries;
using Moq;

namespace Kelp.Feed.Application.Tests.FeedEntries;

public class RecordTripStartedCommandHandlerTests
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    private readonly Mock<IFeedEntryRepository> _repository = new();
    private readonly RecordTripStartedCommandHandler _handler;

    public RecordTripStartedCommandHandlerTests()
    {
        _handler = new RecordTripStartedCommandHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_ANewTrip_Then_SavesATripStartedEntryAndQueuesItAsFeedEntryUpserted()
    {
        // Arrange
        FeedEntry? added = null;
        _repository.Setup(r => r.AddEntryAsync(It.IsAny<FeedEntry>())).Callback<FeedEntry>(entry => added = entry);

        // Act
        await _handler.HandleAsync(new RecordTripStartedCommand(TripId, AnglerId, "Old mill weir", StartedAt));

        // Assert
        Assert.NotNull(added);
        Assert.Multiple(() =>
        {
            Assert.Equal(FeedEntryKind.TripStarted, added.Kind);
            Assert.Equal(TripId, added.TripId);
            Assert.Equal(AnglerId, added.AnglerId);
            Assert.Equal("Old mill weir", added.SpotName);
            Assert.Equal(StartedAt, added.OccurredAt);
        });
        _repository.Verify(r => r.AddToOutbox(FeedEntryUpsertedEvent.From(added)), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_TheTripAlreadyHasAnEntry_Then_SavesNothing()
    {
        // Arrange
        _repository.Setup(r => r.HasTripEntryAsync(FeedEntryKind.TripStarted, TripId)).ReturnsAsync(true);

        // Act
        await _handler.HandleAsync(new RecordTripStartedCommand(TripId, AnglerId, "Old mill weir", StartedAt));

        // Assert
        _repository.Verify(r => r.AddEntryAsync(It.IsAny<FeedEntry>()), Times.Never);
        _repository.Verify(r => r.AddToOutbox(It.IsAny<FeedEntryUpsertedEvent>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}
