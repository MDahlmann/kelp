using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

/// <summary>
/// Fills in the Conditions of a Catch's CatchLogged entry, from a <c>catch-conditions-captured</c> event. A redelivered
/// event writes the same values again. Its handler throws <see cref="KeyNotFoundException"/> if the entry doesn't exist
/// yet.
/// </summary>
public record RecordCatchConditionsCommand(Guid CatchId, Conditions Conditions) : ICommand;
