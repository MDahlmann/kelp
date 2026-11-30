using Kelp.Client.Anglers;
using Kelp.Client.Feed;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Client.Tests.Feed;

public class FeedEntryViewModelTests
{
    private static readonly Guid Jonas = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
    private static readonly Guid TripId = Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly AnglerDirectory Directory = new([new AnglerViewModel(Jonas, "Jonas")]);

    [Fact]
    public void From_Given_TripStartedAtASpot_Then_SaysWhoStartedATripWhere()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, "The old pier");

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory);

        // Assert
        Assert.Equal("Jonas started a Trip at The old pier", viewModel.Text);
    }

    [Fact]
    public void From_Given_TripStartedWithoutSpotName_Then_SaysWhoStartedATrip()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory);

        // Assert
        Assert.Equal("Jonas started a Trip", viewModel.Text);
    }

    [Fact]
    public void From_Given_AnAnglerMissingFromTheList_Then_NamesThemUnknown()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Guid.NewGuid(), StartedAt, TripId, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory);

        // Assert
        Assert.Equal("Unknown Angler started a Trip", viewModel.Text);
    }

    [Fact]
    public void From_Given_AnEntry_Then_KeepsWhenItOccurred()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory);

        // Assert
        Assert.Equal(StartedAt, viewModel.OccurredAt);
    }
}
