namespace Kelp.Trips.Application.Trips;

/// <summary>
/// The <c>trip-started</c> event. Subscribers keep their own copies, so it must match
/// <c>contracts/events/trip-started.json</c>.
/// </summary>
public record TripStartedEvent(Guid TripId, Guid AnglerId, string? SpotName, DateTimeOffset StartedAt);
