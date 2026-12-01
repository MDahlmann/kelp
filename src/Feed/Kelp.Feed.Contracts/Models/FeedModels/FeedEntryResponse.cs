namespace Kelp.Feed.Contracts.Models.FeedModels;

/// <summary>
/// One Feed entry, as <c>GET /api/feed</c> lists it. <see cref="OccurredAt"/> is the event's own timestamp, and also
/// the <c>before</c> value that asks for the entries older than this one. <see cref="CatchId"/> is set only on
/// CatchLogged entries.
/// </summary>
public record FeedEntryResponse(
    Guid Id,
    FeedEntryKind Kind,
    Guid AnglerId,
    DateTimeOffset OccurredAt,
    Guid TripId,
    Guid? CatchId,
    string? SpotName);
