using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Client.Feed;

/// <summary>
/// One Feed entry as the Feed screen shows it: an icon, a sentence naming the Angler, an optional line of
/// <see cref="Details"/> (a Catch's length and weight), and when it happened. Tapping it opens the Trip it belongs to.
/// </summary>
public record FeedEntryViewModel(Guid Id, Guid TripId, string Icon, string Text, string? Details, DateTimeOffset OccurredAt)
{
    public static FeedEntryViewModel From(FeedEntryResponse entry, AnglerDirectory anglers, SpeciesDirectory species)
    {
        var angler = anglers.GetDisplayName(entry.AnglerId);
        var at = entry.SpotName is { } spotName ? $" at {spotName}" : "";

        // The finish slice adds the TripFinished sentence.
        var (icon, text, details) = entry.Kind switch
        {
            FeedEntryKind.TripStarted => ("🚣", $"{angler} started a Trip{at}", null),
            FeedEntryKind.CatchLogged => (
                "🐟",
                $"{angler} caught a {species.GetDisplayName(entry.Species ?? "")}{at}",
                CatchMeasurements.Format(entry.LengthCm, entry.WeightKg)),
            _ => ("🎣", $"{angler}: {entry.Kind}", (string?)null)
        };

        return new FeedEntryViewModel(entry.Id, entry.TripId, icon, text, details, entry.OccurredAt);
    }
}
