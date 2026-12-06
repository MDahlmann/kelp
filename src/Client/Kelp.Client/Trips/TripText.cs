namespace Kelp.Client.Trips;

/// <summary>How a Trip's duration and Catch count read, the same in the active-Trip banner and the Feed.</summary>
public static class TripText
{
    /// <summary>What shows in place of a Trip's Spot name when the Angler named none.</summary>
    public const string NoSpotName = "No Spot name";

    /// <summary>"1 Catch" or "3 Catches".</summary>
    public static string CatchCount(int catchCount) => catchCount == 1 ? "1 Catch" : $"{catchCount} Catches";

    /// <summary>Whole minutes, "42 min", or hours and minutes from an hour on, "4h 34m". Never negative.</summary>
    public static string Duration(TimeSpan elapsed)
    {
        // Times are the server's, so a browser clock that runs behind could make the active Trip's negative.
        var minutes = Math.Max(0, (int)elapsed.TotalMinutes);
        return minutes < 60 ? $"{minutes} min" : $"{minutes / 60}h {minutes % 60}m";
    }
}
