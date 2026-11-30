namespace Kelp.Feed.Application.FeedEntries;

/// <summary>Adds the TripStarted entry for a <c>trip-started</c> event. A redelivered event changes nothing.</summary>
public record RecordTripStartedCommand(Guid TripId, Guid AnglerId, string? SpotName, DateTimeOffset StartedAt) : ICommand;
