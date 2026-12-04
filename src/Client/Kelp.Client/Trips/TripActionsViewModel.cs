using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.Trips;

/// <summary>What the one floating button does.</summary>
public enum FloatingAction
{
    StartTrip,
    LogCatch
}

/// <summary>
/// The floating button and the green active-Trip banner shown on every screen, chosen from the Angler's active Trip.
/// <see cref="BannerText"/> is <c>null</c> when there is no banner.
/// </summary>
public record TripActionsViewModel(FloatingAction FloatingAction, string? BannerText)
{
    public static TripActionsViewModel From(ActiveTripResponse? activeTrip, DateTimeOffset now)
    {
        if (activeTrip is null) return new TripActionsViewModel(FloatingAction.StartTrip, null);

        var at = activeTrip.SpotName is { } spotName ? $" at {spotName}" : "";
        var banner = $"Your Trip is active{at} · {TripText.Duration(now - activeTrip.StartedAt)} · {TripText.CatchCount(activeTrip.CatchCount)}";

        return new TripActionsViewModel(FloatingAction.LogCatch, banner);
    }
}
