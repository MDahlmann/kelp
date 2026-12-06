using Kelp.Feed.Application.FeedEntries;
using Kelp.Feed.Domain.FeedEntries;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kelp.Feed.Infrastructure.FeedEntries;

public class FeedEntryRepository : IFeedEntryRepository
{
    private const string FeedEntryUpsertedTopic = "feed-entry-upserted";

    private readonly FeedDbContext _db;

    public FeedEntryRepository(FeedDbContext db)
    {
        _db = db;
    }

    public async Task<bool> HasTripEntryAsync(FeedEntryKind kind, Guid tripId)
        => await _db.FeedEntries.AnyAsync(f => f.Kind == kind && f.TripId == tripId && f.CatchId == null);

    public async Task<bool> HasCatchEntryAsync(FeedEntryKind kind, Guid catchId)
        => await _db.FeedEntries.AnyAsync(f => f.Kind == kind && f.CatchId == catchId);

    public async Task AddEntryAsync(FeedEntry entry)
        => await _db.FeedEntries.AddAsync(entry);

    public void AddToOutbox(FeedEntryUpsertedEvent feedEntryUpserted)
        => _db.AddToOutbox(FeedEntryUpsertedTopic, feedEntryUpserted);

    public async Task SaveChangesAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: FeedDbContext.OneEntryPerEventIndex
        })
        {
            // The same event, delivered twice at once, raced past the handler's check: the first one's entry stands,
            // and the second's feed-entry-upserted is dropped with it.
            _db.ChangeTracker.Clear();
        }
    }
}
