namespace Kelp.Catches.API.Events;

/// <summary>
/// Catches' own copy of the <c>trip-started</c> event (ADR 0003). It must match
/// <c>contracts/events/trip-started.json</c>.
/// </summary>
public record TripStartedEvent(Guid TripId, Guid AnglerId, string? SpotName, DateTimeOffset StartedAt);
