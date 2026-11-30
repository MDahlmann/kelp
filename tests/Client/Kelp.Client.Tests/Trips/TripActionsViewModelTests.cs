using Kelp.Client.Trips;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.Tests.Trips;

public class TripActionsViewModelTests
{
    private static readonly Guid AnglerId = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    [Fact]
    public void From_Given_NoActiveTrip_Then_OffersStartTripWithNoBanner()
    {
        // Act
        var actions = TripActionsViewModel.From(null, 0, StartedAt);

        // Assert
        Assert.Equal(new TripActionsViewModel(FloatingAction.StartTrip, null), actions);
    }

    [Fact]
    public void From_Given_ActiveTripAtASpot_Then_OffersLogCatchAndShowsTheBanner()
    {
        // Arrange
        var activeTrip = new ActiveTripResponse(AnglerId, Guid.NewGuid(), "Old mill weir", StartedAt);

        // Act
        var actions = TripActionsViewModel.From(activeTrip, 0, StartedAt.AddMinutes(25).AddSeconds(40));

        // Assert
        Assert.Equal(
            new TripActionsViewModel(FloatingAction.LogCatch, "Your Trip is active at Old mill weir · 25 min · 0 Catches"),
            actions);
    }

    [Fact]
    public void From_Given_ActiveTripWithoutSpotName_Then_BannerNamesNoSpot()
    {
        // Arrange
        var activeTrip = new ActiveTripResponse(AnglerId, Guid.NewGuid(), null, StartedAt);

        // Act
        var actions = TripActionsViewModel.From(activeTrip, 0, StartedAt.AddMinutes(3));

        // Assert
        Assert.Equal("Your Trip is active · 3 min · 0 Catches", actions.BannerText);
    }

    [Fact]
    public void From_Given_TripRunningOverAnHour_Then_BannerShowsHoursAndMinutes()
    {
        // Arrange
        var activeTrip = new ActiveTripResponse(AnglerId, Guid.NewGuid(), "Reed bed", StartedAt);

        // Act
        var actions = TripActionsViewModel.From(activeTrip, 2, StartedAt.AddHours(2).AddMinutes(5));

        // Assert
        Assert.Equal("Your Trip is active at Reed bed · 2h 5m · 2 Catches", actions.BannerText);
    }

    [Fact]
    public void From_Given_OneCatch_Then_BannerSaysCatchInTheSingular()
    {
        // Arrange
        var activeTrip = new ActiveTripResponse(AnglerId, Guid.NewGuid(), "Reed bed", StartedAt);

        // Act
        var actions = TripActionsViewModel.From(activeTrip, 1, StartedAt.AddMinutes(10));

        // Assert
        Assert.Equal("Your Trip is active at Reed bed · 10 min · 1 Catch", actions.BannerText);
    }

    [Fact]
    public void From_Given_BrowserClockBehindTheServer_Then_DurationIsZeroRatherThanNegative()
    {
        // Arrange
        var activeTrip = new ActiveTripResponse(AnglerId, Guid.NewGuid(), null, StartedAt);

        // Act
        var actions = TripActionsViewModel.From(activeTrip, 0, StartedAt.AddMinutes(-2));

        // Assert
        Assert.Equal("Your Trip is active · 0 min · 0 Catches", actions.BannerText);
    }
}
