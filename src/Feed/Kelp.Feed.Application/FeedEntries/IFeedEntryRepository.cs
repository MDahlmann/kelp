using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

/// <summary>
/// Stores Feed entries and the events they announce. Events added with <see cref="AddToOutbox"/> are written by the
/// same <see cref="SaveChangesAsync"/> as the entry (ADR 0002).
/// </summary>
public interface IFeedEntryRepository
{
    /// <summary>Whether the Trip already has an entry of <paramref name="kind"/>, such as its TripStarted entry.</summary>
    Task<bool> HasTripEntryAsync(FeedEntryKind kind, Guid tripId);

    /// <summary>Whether the Catch already has an entry of <paramref name="kind"/>, such as its CatchLogged entry.</summary>
    Task<bool> HasCatchEntryAsync(FeedEntryKind kind, Guid catchId);

    Task AddEntryAsync(FeedEntry entry);

    /// <summary>Queues <c>feed-entry-upserted</c> for the outbox. Nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void AddToOutbox(FeedEntryUpsertedEvent feedEntryUpserted);

    /// <summary>
    /// Commits the changes and queued events together. An entry that a redelivered event added in the instant after the
    /// handler's check is refused by the unique key and silently dropped with its queued events, so a duplicate is a
    /// no-op whichever way it races.
    /// </summary>
    Task SaveChangesAsync();
}
