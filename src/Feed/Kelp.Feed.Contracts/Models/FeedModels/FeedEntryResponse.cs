namespace Kelp.Feed.Contracts.Models.FeedModels;

/// <summary>
/// One Feed entry, as <c>GET /api/feed</c> lists it. <see cref="OccurredAt"/> is the event's own timestamp, and also
/// the <c>before</c> value that asks for the entries older than this one. <see cref="CatchId"/> and the Catch fields
/// (<see cref="Species"/>, its code such as <c>RainbowTrout</c>, <see cref="LengthCm"/> and <see cref="WeightKg"/>) are
/// set only on CatchLogged entries, and <see cref="SpotName"/> is then the Catch's own.
/// </summary>
public record FeedEntryResponse(
    Guid Id,
    FeedEntryKind Kind,
    Guid AnglerId,
    DateTimeOffset OccurredAt,
    Guid TripId,
    Guid? CatchId,
    string? SpotName,
    string? Species,
    decimal? LengthCm,
    decimal? WeightKg);
