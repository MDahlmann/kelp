using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Client.Feed;
using Kelp.Feed.Contracts.Models.FeedModels;
using ConditionsResponse = Kelp.Feed.Contracts.Models.FeedModels.ConditionsResponse;

namespace Kelp.Client.Tests.Feed;

public class FeedEntryViewModelTests
{
    private static readonly Guid Jonas = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
    private static readonly Guid TripId = Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly AnglerDirectory Directory = new([new AnglerViewModel(Jonas, "Jonas")]);
    private static readonly Guid CatchId = Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e");
    private static readonly DateTimeOffset LoggedAt = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);
    private static readonly DateTimeOffset FinishedAt = new(2026, 6, 14, 9, 47, 5, TimeSpan.Zero);
    private static readonly SpeciesDirectory Species = new([new SpeciesResponse("Pike", "Pike"), new SpeciesResponse("RainbowTrout", "Rainbow trout")]);

    [Fact]
    public void From_Given_TripStartedWithConditions_Then_ShowsThemAsText()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, "The old pier", null, null, null, null, null, null,
            new ConditionsResponse(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero)));

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("Overcast · 11.4 °C · wind 4.2 m/s SW", viewModel.Conditions);
    }

    [Fact]
    public void From_Given_TripStartedWithoutConditionsYet_Then_ShowsADash()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, "The old pier", null, null, null, null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("—", viewModel.Conditions);
    }

    [Fact]
    public void From_Given_CatchLoggedWithConditions_Then_ShowsThemAsText()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.CatchLogged, Jonas, LoggedAt, TripId, Guid.NewGuid(), null, "Pike", null, null, null, null, null,
            new ConditionsResponse(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero)));

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("Slight rain · 12.8 °C · wind 3.6 m/s SW", viewModel.Conditions);
    }

    [Fact]
    public void From_Given_CatchLoggedWithoutConditionsYet_Then_ShowsADash()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.CatchLogged, Jonas, LoggedAt, TripId, Guid.NewGuid(), null, "Pike", null, null, null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("—", viewModel.Conditions);
    }

    [Fact]
    public void From_Given_TripFinished_Then_HasNoConditionsLine()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripFinished, Jonas, FinishedAt, TripId, null, null, null, null, null, StartedAt, FinishedAt, 2);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Null(viewModel.Conditions);
    }

    [Fact]
    public void From_Given_TripStartedAtASpot_Then_SaysWhoStartedATripWhere()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, "The old pier", null, null, null, null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("Jonas started a Trip at The old pier", viewModel.Text);
    }

    [Fact]
    public void From_Given_TripStartedWithoutSpotName_Then_SaysWhoStartedATrip()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, null, null, null, null, null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("Jonas started a Trip", viewModel.Text);
    }

    [Fact]
    public void From_Given_AnAnglerMissingFromTheList_Then_NamesThemUnknown()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Guid.NewGuid(), StartedAt, TripId, null, null, null, null, null, null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("Unknown Angler started a Trip", viewModel.Text);
    }

    [Fact]
    public void From_Given_AnEntry_Then_KeepsWhenItOccurred()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, null, null, null, null, null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal(StartedAt, viewModel.OccurredAt);
    }

    [Fact]
    public void From_Given_TripStarted_Then_HasNoDetailsAndTheBoatIcon()
    {
        // Arrange
        var entry = new FeedEntryResponse(Guid.NewGuid(), FeedEntryKind.TripStarted, Jonas, StartedAt, TripId, null, null, null, null, null, null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Null(viewModel.Details);
            Assert.Equal("🚣", viewModel.Icon);
        });
    }

    [Fact]
    public void From_Given_CatchLoggedAtASpot_Then_SaysWhoCaughtWhatWhereWithLengthAndWeight()
    {
        // Arrange
        var entry = CatchLogged("Pike", 54.5m, 1.85m, "Reed bed");

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal("Jonas caught a Pike at Reed bed", viewModel.Text);
            Assert.Equal("54.5 cm · 1.85 kg", viewModel.Details);
            Assert.Equal("🐟", viewModel.Icon);
            Assert.Equal(LoggedAt, viewModel.OccurredAt);
        });
    }

    [Fact]
    public void From_Given_CatchLoggedWithoutSpotNameLengthOrWeight_Then_SaysWhoCaughtWhatWithNoDetails()
    {
        // Arrange
        var entry = CatchLogged("Pike", null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal("Jonas caught a Pike", viewModel.Text);
            Assert.Null(viewModel.Details);
        });
    }

    [Fact]
    public void From_Given_CatchLoggedWithOnlyAWeight_Then_DetailsShowTheWeight()
    {
        // Arrange
        var entry = CatchLogged("Pike", null, 2m, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("2 kg", viewModel.Details);
    }

    [Fact]
    public void From_Given_ASpeciesCode_Then_NamesTheSpeciesByItsDisplayName()
    {
        // Arrange
        var entry = CatchLogged("RainbowTrout", null, null, null);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("Jonas caught a Rainbow trout", viewModel.Text);
    }

    [Fact]
    public void From_Given_TripFinished_Then_SaysWhoFinishedATripWithTheCatchCountAndDuration()
    {
        // Arrange
        var entry = TripFinished(3, StartedAt, FinishedAt);

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal("Jonas finished a Trip", viewModel.Text);
            Assert.Equal("3 Catches · 4h 34m", viewModel.Details);
            Assert.Equal("🏁", viewModel.Icon);
            Assert.Equal(FinishedAt, viewModel.OccurredAt);
        });
    }

    [Fact]
    public void From_Given_TripFinishedWithOneCatchWithinTheHour_Then_DetailsSayCatchInTheSingularAndMinutes()
    {
        // Arrange
        var entry = TripFinished(1, StartedAt, StartedAt.AddMinutes(42));

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("1 Catch · 42 min", viewModel.Details);
    }

    [Fact]
    public void From_Given_TripFinishedWithNoCatches_Then_DetailsSayNoCatches()
    {
        // Arrange
        var entry = TripFinished(0, StartedAt, StartedAt.AddHours(2));

        // Act
        var viewModel = FeedEntryViewModel.From(entry, Directory, Species);

        // Assert
        Assert.Equal("0 Catches · 2h 0m", viewModel.Details);
    }

    private static FeedEntryResponse TripFinished(int catchCount, DateTimeOffset startedAt, DateTimeOffset finishedAt)
        => new(Guid.NewGuid(), FeedEntryKind.TripFinished, Jonas, finishedAt, TripId, null, null, null, null, null, startedAt, finishedAt, catchCount);

    private static FeedEntryResponse CatchLogged(string species, decimal? lengthCm, decimal? weightKg, string? spotName)
        => new(Guid.NewGuid(), FeedEntryKind.CatchLogged, Jonas, LoggedAt, TripId, CatchId, spotName, species, lengthCm, weightKg, null, null, null);
}
