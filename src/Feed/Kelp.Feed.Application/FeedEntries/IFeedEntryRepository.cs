using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

/// <summary>Stores Feed entries.</summary>
public interface IFeedEntryRepository
{
    /// <summary>Whether the Trip already has an entry of <paramref name="kind"/>, such as its TripStarted entry.</summary>
    Task<bool> HasTripEntryAsync(FeedEntryKind kind, Guid tripId);

    /// <summary>Whether the Catch already has an entry of <paramref name="kind"/>, such as its CatchLogged entry.</summary>
    Task<bool> HasCatchEntryAsync(FeedEntryKind kind, Guid catchId);

    /// <summary>The Catch's entry of <paramref name="kind"/>, such as its CatchLogged entry, or <c>null</c> if there is none yet.</summary>
    Task<FeedEntry?> GetCatchEntryAsync(FeedEntryKind kind, Guid catchId);

    /// <summary>The Trip's entry of <paramref name="kind"/>, such as its TripStarted entry, or <c>null</c> if there is none yet.</summary>
    Task<FeedEntry?> GetTripEntryAsync(FeedEntryKind kind, Guid tripId);

    Task AddEntryAsync(FeedEntry entry);

    /// <summary>
    /// Commits the changes. An entry that a redelivered event added in the instant after the handler's check is
    /// refused by the unique key and silently dropped, so a duplicate is a no-op whichever way it races.
    /// </summary>
    Task SaveChangesAsync();
}
