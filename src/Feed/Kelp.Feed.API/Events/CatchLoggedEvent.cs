namespace Kelp.Feed.API.Events;

/// <summary>
/// Feed's own copy of the <c>catch-logged</c> event (ADR 0003). It must match <c>contracts/events/catch-logged.json</c>.
/// <see cref="Species"/> is the Species code, which Feed keeps as an opaque string.
/// </summary>
public record CatchLoggedEvent(
    Guid CatchId,
    Guid TripId,
    Guid AnglerId,
    string Species,
    decimal? LengthCm,
    decimal? WeightKg,
    string? SpotName,
    DateTimeOffset LoggedAt);
