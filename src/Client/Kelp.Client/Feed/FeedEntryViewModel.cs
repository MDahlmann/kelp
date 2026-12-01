using System.Globalization;
using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Client.Feed;

/// <summary>
/// One Feed entry as the Feed screen shows it: an icon, a sentence naming the Angler, an optional line of
/// <see cref="Details"/> (a Catch's length and weight), and when it happened.
/// </summary>
public record FeedEntryViewModel(Guid Id, string Icon, string Text, string? Details, DateTimeOffset OccurredAt)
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
                CatchDetails(entry.LengthCm, entry.WeightKg)),
            _ => ("🎣", $"{angler}: {entry.Kind}", (string?)null)
        };

        return new FeedEntryViewModel(entry.Id, icon, text, details, entry.OccurredAt);
    }

    // Invariant culture, so a length reads "54.5 cm" whatever the browser's locale.
    private static string? CatchDetails(decimal? lengthCm, decimal? weightKg)
    {
        List<string> parts = [];
        if (lengthCm is { } length) parts.Add(string.Create(CultureInfo.InvariantCulture, $"{length:0.##} cm"));
        if (weightKg is { } weight) parts.Add(string.Create(CultureInfo.InvariantCulture, $"{weight:0.###} kg"));
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }
}
