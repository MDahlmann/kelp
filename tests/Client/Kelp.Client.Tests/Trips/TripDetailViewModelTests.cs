using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using CatchConditionsResponse = Kelp.Catches.Contracts.Models.CatchModels.ConditionsResponse;
using ConditionsResponse = Kelp.Trips.Contracts.Models.TripModels.ConditionsResponse;

namespace Kelp.Client.Tests.Trips;

public class TripDetailViewModelTests
{
    private static readonly Guid Mikkel = Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961");
    private static readonly Guid Jonas = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
    private static readonly Guid TripId = Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly DateTimeOffset FinishedAt = new(2026, 6, 14, 9, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LoggedAt = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);
    private static readonly AnglerDirectory Anglers = new([new AnglerViewModel(Mikkel, "Mikkel"), new AnglerViewModel(Jonas, "Jonas")]);
    private static readonly SpeciesDirectory Species = new([new SpeciesResponse("Pike", "Pike"), new SpeciesResponse("RainbowTrout", "Rainbow trout")]);

    [Fact]
    public void From_Given_TheAnglersOwnActiveTrip_Then_IsTheActiveTripScreen()
    {
        // Arrange
        var detail = Detail(Mikkel, finishedAt: null);

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.True(viewModel.IsActiveTrip);
            Assert.Equal("Active Trip", viewModel.Title);
        });
    }

    [Fact]
    public void From_Given_TheAnglersOwnFinishedTrip_Then_IsTheirTripButNotTheActiveTripScreen()
    {
        // Arrange
        var detail = Detail(Mikkel, FinishedAt);

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.False(viewModel.IsActiveTrip);
            Assert.Equal("Your Trip", viewModel.Title);
        });
    }

    [Fact]
    public void From_Given_AnotherAnglersActiveTrip_Then_IsReadOnlyAndNamedAfterThem()
    {
        // Arrange
        var detail = Detail(Jonas, finishedAt: null);

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.False(viewModel.IsActiveTrip);
            Assert.Equal("Jonas's Trip", viewModel.Title);
        });
    }

    [Fact]
    public void From_Given_ATrip_Then_ShowsItsSpotNameStartAndFinish()
    {
        // Arrange
        var detail = Detail(Jonas, FinishedAt, spotName: "Old mill weir");

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal("Old mill weir", viewModel.SpotName);
            Assert.Equal(StartedAt, viewModel.StartedAt);
            Assert.Equal(FinishedAt, viewModel.FinishedAt);
        });
    }

    [Fact]
    public void From_Given_ATripWithoutSpotName_Then_SaysSo()
    {
        // Arrange
        var detail = Detail(Jonas, FinishedAt, spotName: null);

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.Equal("No Spot name", viewModel.SpotName);
    }

    [Fact]
    public void From_Given_ACatch_Then_ShowsItsSpeciesByNameWithLengthWeightSpotNameAndNote()
    {
        // Arrange
        var detail = Detail(Jonas, FinishedAt, catches: [Catch("RainbowTrout", 54.5m, 1.85m, "Reed bed", "On a spinner")]);

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        var tripCatch = Assert.Single(viewModel.Catches);
        Assert.Multiple(() =>
        {
            Assert.Equal("Rainbow trout", tripCatch.Species);
            Assert.Equal("54.5 cm · 1.85 kg", tripCatch.Details);
            Assert.Equal("Reed bed", tripCatch.SpotName);
            Assert.Equal("On a spinner", tripCatch.Note);
            Assert.Equal(LoggedAt, tripCatch.LoggedAt);
        });
    }

    [Fact]
    public void From_Given_ACatchWithOnlyASpecies_Then_HasNoDetailsSpotNameOrNote()
    {
        // Arrange
        var detail = Detail(Jonas, FinishedAt, catches: [Catch("Pike", null, null, null, null)]);

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        var tripCatch = Assert.Single(viewModel.Catches);
        Assert.Multiple(() =>
        {
            Assert.Equal("Pike", tripCatch.Species);
            Assert.Null(tripCatch.Details);
            Assert.Null(tripCatch.SpotName);
            Assert.Null(tripCatch.Note);
        });
    }

    [Fact]
    public void From_Given_ATripWithConditions_Then_ShowsThemAsText()
    {
        // Arrange
        var detail = Detail(Mikkel, finishedAt: null) with
        {
            Trip = new TripResponse(TripId, Mikkel, "Old mill weir", StartedAt, null, 0,
                new ConditionsResponse(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero)))
        };

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.Equal("Overcast · 11.4 °C · wind 4.2 m/s SW", viewModel.Conditions);
    }

    [Fact]
    public void From_Given_ATripWithoutConditions_Then_ShowsADash()
    {
        // Arrange
        var detail = Detail(Mikkel, finishedAt: null);

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.Equal("—", viewModel.Conditions);
    }

    [Fact]
    public void From_Given_CatchesWithAndWithoutConditions_Then_ShowsEachCatchsOwnAsTextOrADash()
    {
        // Arrange
        var withConditions = Catch("Pike", null, null, null, null) with
        {
            Conditions = new CatchConditionsResponse(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero))
        };
        var withoutConditions = Catch("RainbowTrout", null, null, null, null);
        var detail = Detail(Jonas, finishedAt: null, catches: [withConditions, withoutConditions]);

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.Equal(["Slight rain · 12.8 °C · wind 3.6 m/s SW", "—"], viewModel.Catches.Select(c => c.Conditions));
    }

    [Fact]
    public void From_Given_CatchesUnavailable_Then_FlagsThem()
    {
        // Arrange
        var detail = Detail(Jonas, FinishedAt) with { CatchesUnavailable = true };

        // Act
        var viewModel = TripDetailViewModel.From(detail, Mikkel, Anglers, Species);

        // Assert
        Assert.True(viewModel.CatchesUnavailable);
    }

    private static TripDetailResponse Detail(Guid anglerId, DateTimeOffset? finishedAt, string? spotName = null, List<CatchResponse>? catches = null)
        => new(new TripResponse(TripId, anglerId, spotName, StartedAt, finishedAt, catches?.Count ?? 0), catches ?? [], false);

    private static CatchResponse Catch(string species, decimal? lengthCm, decimal? weightKg, string? spotName, string? note)
        => new(Guid.NewGuid(), TripId, Jonas, species, lengthCm, weightKg, spotName, note, LoggedAt);
}
