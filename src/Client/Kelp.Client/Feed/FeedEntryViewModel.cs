using Kelp.Client.Anglers;
using Kelp.Feed.Contracts.Models.FeedModels;

namespace Kelp.Client.Feed;

/// <summary>One Feed entry as the Feed screen shows it: a sentence naming the Angler, and when it happened.</summary>
public record FeedEntryViewModel(Guid Id, string Text, DateTimeOffset OccurredAt)
{
    public static FeedEntryViewModel From(FeedEntryResponse entry, AnglerDirectory anglers)
    {
        var angler = anglers.GetDisplayName(entry.AnglerId);
        var at = entry.SpotName is { } spotName ? $" at {spotName}" : "";

        // Only TripStarted entries reach the Feed so far; the Catch and finish slices add their sentences.
        var text = entry.Kind switch
        {
            FeedEntryKind.TripStarted => $"{angler} started a Trip{at}",
            _ => $"{angler}: {entry.Kind}"
        };

        return new FeedEntryViewModel(entry.Id, text, entry.OccurredAt);
    }
}
