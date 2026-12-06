using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Domain.FeedEntries;
using Moq;

namespace Kelp.Feed.Application.Tests.FeedEntries;

public class RecordCatchLoggedCommandHandlerTests
{
    private static readonly Guid CatchId = Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e");
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");
    private static readonly DateTimeOffset LoggedAt = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);

    private readonly Mock<IFeedEntryRepository> _repository = new();
    private readonly RecordCatchLoggedCommandHandler _handler;

    public RecordCatchLoggedCommandHandlerTests()
    {
        _handler = new RecordCatchLoggedCommandHandler(_repository.Object);
    }

    [Fact]
    public async Task HandleAsync_Given_ANewCatch_Then_SavesACatchLoggedEntryAndQueuesItAsFeedEntryUpserted()
    {
        // Arrange
        FeedEntry? added = null;
        _repository.Setup(r => r.AddEntryAsync(It.IsAny<FeedEntry>())).Callback<FeedEntry>(entry => added = entry);

        // Act
        await _handler.HandleAsync(new RecordCatchLoggedCommand(CatchId, TripId, AnglerId, "Pike", 54.5m, 1.85m, "Reed bed", LoggedAt));

        // Assert
        Assert.NotNull(added);
        Assert.Multiple(() =>
        {
            Assert.Equal(FeedEntryKind.CatchLogged, added.Kind);
            Assert.Equal(CatchId, added.CatchId);
            Assert.Equal(TripId, added.TripId);
            Assert.Equal(AnglerId, added.AnglerId);
            Assert.Equal("Pike", added.Species);
            Assert.Equal(54.5m, added.LengthCm);
            Assert.Equal(1.85m, added.WeightKg);
            Assert.Equal("Reed bed", added.SpotName);
            Assert.Equal(LoggedAt, added.OccurredAt);
        });
        _repository.Verify(r => r.AddToOutbox(FeedEntryUpsertedEvent.From(added)), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_Given_TheCatchAlreadyHasAnEntry_Then_SavesNothing()
    {
        // Arrange
        _repository.Setup(r => r.HasCatchEntryAsync(FeedEntryKind.CatchLogged, CatchId)).ReturnsAsync(true);

        // Act
        await _handler.HandleAsync(new RecordCatchLoggedCommand(CatchId, TripId, AnglerId, "Pike", null, null, null, LoggedAt));

        // Assert
        _repository.Verify(r => r.AddEntryAsync(It.IsAny<FeedEntry>()), Times.Never);
        _repository.Verify(r => r.AddToOutbox(It.IsAny<FeedEntryUpsertedEvent>()), Times.Never);
        _repository.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}
