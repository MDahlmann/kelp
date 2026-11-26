namespace Kelp.Trips.API.Events;

public record TripStartedEvent(Guid TripId, Guid AnglerId, string? SpotName, DateTimeOffset StartedAt);
