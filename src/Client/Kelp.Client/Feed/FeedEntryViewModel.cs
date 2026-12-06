using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Client.Conditions;
using Kelp.Client.Trips;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Client.Feed;

/// <summary>
/// One Feed entry as the Feed screen shows it: an icon, a sentence naming the Angler, an optional line of
/// <see cref="Details"/> (a Catch's length and weight, or a finished Trip's Catch count and duration), and when it
/// happened. TripStarted and CatchLogged entries also have a line of <see cref="Conditions"/>, a dash until they are
/// captured, which shows the next time the Feed loads. Tapping it opens the Trip it belongs to.
/// </summary>
public record FeedEntryViewModel(Guid Id, Guid TripId, string Icon, string Text, string? Details, DateTimeOffset OccurredAt, string? Conditions)
{
    public static FeedEntryViewModel From(FeedEntryResponse entry, AnglerDirectory anglers, SpeciesDirectory species)
    {
        var angler = anglers.GetDisplayName(entry.AnglerId);
        var at = entry.SpotName is { } spotName ? $" at {spotName}" : "";

        // Only TripStarted and CatchLogged entries get Conditions, so only they have a Conditions line.
        var (icon, text, details, conditions) = entry.Kind switch
        {
            FeedEntryKind.TripStarted => ("🚣", $"{angler} started a Trip{at}", null, ConditionsText.Format(entry.Conditions)),
            FeedEntryKind.CatchLogged => (
                "🐟",
                $"{angler} caught a {species.GetDisplayName(entry.Species ?? "")}{at}",
                CatchMeasurements.Format(entry.LengthCm, entry.WeightKg),
                ConditionsText.Format(entry.Conditions)),
            FeedEntryKind.TripFinished => ("🏁", $"{angler} finished a Trip", FinishedTripDetails(entry), (string?)null),
            _ => ("🎣", $"{angler}: {entry.Kind}", (string?)null, (string?)null)
        };

        return new FeedEntryViewModel(entry.Id, entry.TripId, icon, text, details, entry.OccurredAt, conditions);
    }

    // A TripFinished entry always carries all three, so a missing one is left out rather than shown wrong.
    private static string? FinishedTripDetails(FeedEntryResponse entry)
        => entry is { CatchCount: { } catchCount, StartedAt: { } startedAt, FinishedAt: { } finishedAt }
            ? $"{TripText.CatchCount(catchCount)} · {TripText.Duration(finishedAt - startedAt)}"
            : null;
}
