using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

/// <summary>
/// Fills in the Conditions of a Trip's TripStarted entry, from a <c>trip-conditions-captured</c> event. A redelivered
/// event writes the same values again. Its handler throws <see cref="KeyNotFoundException"/> if the entry doesn't exist
/// yet.
/// </summary>
public record RecordTripConditionsCommand(Guid TripId, Conditions Conditions) : ICommand;
