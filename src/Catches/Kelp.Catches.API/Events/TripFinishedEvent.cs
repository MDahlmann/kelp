namespace Kelp.Catches.API.Events;

/// <summary>
/// Catches' own copy of the <c>trip-finished</c> event (ADR 0003). It must match
/// <c>contracts/events/trip-finished.json</c>.
/// </summary>
public record TripFinishedEvent(Guid TripId, Guid AnglerId, DateTimeOffset StartedAt, DateTimeOffset FinishedAt, int CatchCount);
