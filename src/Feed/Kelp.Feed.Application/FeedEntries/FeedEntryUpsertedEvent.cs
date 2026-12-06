using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

/// <summary>
/// The <c>feed-entry-upserted</c> event: the full Feed entry, in the same shape <c>GET /api/feed</c> returns. Feed
/// publishes it whenever it inserts or amends an entry. It must match <c>contracts/events/feed-entry-upserted.*.json</c>,
/// apart from <c>conditions</c>, which Feed doesn't keep yet.
/// </summary>
public record FeedEntryUpsertedEvent(
    Guid Id,
    FeedEntryKind Kind,
    Guid AnglerId,
    DateTimeOffset OccurredAt,
    Guid TripId,
    Guid? CatchId,
    string? SpotName,
    string? Species,
    decimal? LengthCm,
    decimal? WeightKg,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    int? CatchCount)
{
    public static FeedEntryUpsertedEvent From(FeedEntry entry)
        => new(
            entry.Id,
            entry.Kind,
            entry.AnglerId,
            entry.OccurredAt,
            entry.TripId,
            entry.CatchId,
            entry.SpotName,
            entry.Species,
            entry.LengthCm,
            entry.WeightKg,
            entry.StartedAt,
            entry.FinishedAt,
            entry.CatchCount);
}
