namespace Kelp.Catches.Application.Catches;

/// <summary>
/// The <c>catch-logged</c> event. Subscribers keep their own copies, so it must match
/// <c>contracts/events/catch-logged.json</c>. <see cref="Species"/> is the Species code, which other services treat
/// as an opaque string.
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
