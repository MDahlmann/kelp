using Kelp.ServiceDefaults.Outbox;
using Kelp.Trips.Domain.Trips;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Trips.Infrastructure;

public class TripsDbContext(DbContextOptions<TripsDbContext> options) : DbContext(options)
{
    /// <summary>The unique index that allows one active Trip per Angler. The repository turns a violation into 409.</summary>
    public const string OneActiveTripPerAnglerIndex = "IX_Trips_AnglerId_Active";

    public DbSet<Trip> Trips => Set<Trip>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Trip>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).ValueGeneratedNever();
            e.Property(t => t.SpotName).HasMaxLength(Trip.SpotNameMaxLength);
            e.OwnsOne(t => t.StartLocation, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("StartLatitude");
                location.Property(l => l.Longitude).HasColumnName("StartLongitude");
            });

            // Backs up the Start Trip handler's check against two starts that race past it.
            e.HasIndex(t => t.AnglerId)
                .IsUnique()
                .HasFilter("\"FinishedAt\" IS NULL")
                .HasDatabaseName(OneActiveTripPerAnglerIndex);
        });

        modelBuilder.AddOutboxMessages();
    }
}
