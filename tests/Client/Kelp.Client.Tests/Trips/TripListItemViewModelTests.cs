using Kelp.Client.Trips;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.Tests.Trips;

public class TripListItemViewModelTests
{
    private static readonly Guid Mikkel = Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961");
    private static readonly Guid Jonas = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
    private static readonly Guid TripId = Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);
    private static readonly DateTimeOffset FinishedAt = new(2026, 6, 14, 9, 46, 33, TimeSpan.Zero);

    [Fact]
    public void From_Given_TheAnglersOwnActiveTrip_Then_OpensTheActiveTripScreen()
    {
        // Arrange
        var trip = new TripResponse(TripId, Mikkel, "Old mill weir", StartedAt, null, 2);

        // Act
        var item = TripListItemViewModel.From(trip, Mikkel);

        // Assert
        Assert.Equal(
            new TripListItemViewModel(TripId, "trips/34f83610-0c59-4108-92cd-78aa368c9f9f", "Old mill weir", StartedAt, "Active Trip", "2 Catches"),
            item);
    }

    [Fact]
    public void From_Given_AnotherAnglersActiveTrip_Then_SaysTheyAreStillFishing()
    {
        // Arrange
        var trip = new TripResponse(TripId, Jonas, "Old mill weir", StartedAt, null, 1);

        // Act
        var item = TripListItemViewModel.From(trip, Mikkel);

        // Assert
        Assert.Equal("Still fishing", item.Status);
    }

    [Fact]
    public void From_Given_AFinishedTrip_Then_ShowsHowLongItLasted()
    {
        // Arrange
        var trip = new TripResponse(TripId, Mikkel, "Old mill weir", StartedAt, FinishedAt, 0);

        // Act
        var item = TripListItemViewModel.From(trip, Mikkel);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal("4h 34m", item.Status);
            Assert.Equal("0 Catches", item.CatchCountText);
        });
    }

    [Fact]
    public void From_Given_NoSpotName_Then_SaysSo()
    {
        // Arrange
        var trip = new TripResponse(TripId, Mikkel, null, StartedAt, FinishedAt, 1);

        // Act
        var item = TripListItemViewModel.From(trip, Mikkel);

        // Assert
        Assert.Equal("No Spot name", item.SpotName);
    }
}
