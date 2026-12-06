namespace Kelp.Feed.Contracts.Models.FeedModels;

/// <summary>
/// One Feed entry, as <c>GET /api/feed</c> lists it. <see cref="OccurredAt"/> is the event's own timestamp, and also
/// the <c>before</c> value that asks for the entries older than this one. <see cref="CatchId"/> and the Catch fields
/// (<see cref="Species"/>, its code such as <c>RainbowTrout</c>, <see cref="LengthCm"/> and <see cref="WeightKg"/>) are
/// set only on CatchLogged entries, and <see cref="SpotName"/> is then the Catch's own. <see cref="StartedAt"/>,
/// <see cref="FinishedAt"/> and <see cref="CatchCount"/> are set only on TripFinished entries, which have no Spot name.
/// <see cref="Conditions"/> are filled in on TripStarted and CatchLogged entries a moment after the entry appears, if
/// they are captured at all, and are never set on TripFinished entries.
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
    decimal? WeightKg,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    int? CatchCount,
    ConditionsResponse? Conditions = null);
