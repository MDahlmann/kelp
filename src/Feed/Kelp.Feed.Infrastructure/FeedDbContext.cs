using Kelp.Feed.Domain.FeedEntries;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Feed.Infrastructure;

public class FeedDbContext(DbContextOptions<FeedDbContext> options) : DbContext(options)
{
    /// <summary>
    /// The natural key that makes a redelivered event a no-op: one entry per Kind and Trip, or per Kind and Catch for
    /// CatchLogged entries. A missing CatchId counts as equal to another missing one, so it holds for Trip entries too.
    /// </summary>
    public const string OneEntryPerEventIndex = "IX_FeedEntries_Kind_TripId_CatchId";

    // A Species code, as Catches writes it.
    private const int SpeciesMaxLength = 20;

    public DbSet<FeedEntry> FeedEntries => Set<FeedEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FeedEntry>(e =>
        {
            e.HasKey(f => f.Id);
            e.Property(f => f.Id).ValueGeneratedNever();
            e.Property(f => f.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(f => f.Species).HasMaxLength(SpeciesMaxLength);

            e.HasIndex(f => new { f.Kind, f.TripId, f.CatchId })
                .IsUnique()
                .AreNullsDistinct(false)
                .HasDatabaseName(OneEntryPerEventIndex);

            // Keyset paging reads newest first by OccurredAt.
            e.HasIndex(f => f.OccurredAt);
        });

        modelBuilder.AddOutboxMessages();
    }
}
