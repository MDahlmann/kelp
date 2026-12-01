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
        var catches = activeTrip.CatchCount == 1 ? "1 Catch" : $"{activeTrip.CatchCount} Catches";
        var banner = $"Your Trip is active{at} · {FormatDuration(now - activeTrip.StartedAt)} · {catches}";

        return new TripActionsViewModel(FloatingAction.LogCatch, banner);
    }

    private static string FormatDuration(TimeSpan elapsed)
    {
        // The start time is the server's, so a browser clock that runs behind could make it negative.
        var minutes = Math.Max(0, (int)elapsed.TotalMinutes);
        return minutes < 60 ? $"{minutes} min" : $"{minutes / 60}h {minutes % 60}m";
    }
}
