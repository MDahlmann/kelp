namespace Kelp.Trips.API.Events;

/// <summary>
/// Trips' own copy of the <c>catch-logged</c> event (ADR 0003). It must match <c>contracts/events/catch-logged.json</c>.
/// Trips reads only the Trip and Catch ids, but the copy keeps every field so the golden sample check stays strict.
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
