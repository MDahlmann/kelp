namespace Kelp.Feed.Application.FeedEntries;

/// <summary>Adds the TripFinished entry for a <c>trip-finished</c> event. A redelivered event changes nothing.</summary>
public record RecordTripFinishedCommand(Guid TripId, Guid AnglerId, DateTimeOffset StartedAt, DateTimeOffset FinishedAt, int CatchCount) : ICommand;
