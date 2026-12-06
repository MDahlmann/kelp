namespace Kelp.Trips.Application.Trips;

/// <summary>
/// The <c>trip-finished</c> event. Subscribers keep their own copies, so it must match
/// <c>contracts/events/trip-finished.json</c>.
/// </summary>
public record TripFinishedEvent(Guid TripId, Guid AnglerId, DateTimeOffset StartedAt, DateTimeOffset FinishedAt, int CatchCount);
