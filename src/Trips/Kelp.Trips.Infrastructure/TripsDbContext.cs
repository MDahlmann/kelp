using Kelp.ServiceDefaults.Outbox;
using Kelp.Trips.Domain.Trips;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Trips.Infrastructure;

public class TripsDbContext(DbContextOptions<TripsDbContext> options) : DbContext(options)
{
    /// <summary>The unique index that allows one active Trip per Angler. The repository turns a violation into 409.</summary>
    public const string OneActiveTripPerAnglerIndex = "IX_Trips_AnglerId_Active";

    /// <summary>
    /// The unique index allowing one CountedCatches row per Trip and Catch. It makes a redelivered <c>catch-logged</c>
    /// a no-op, so the repository drops a violation of it.
    /// </summary>
    public const string OneCountPerCatchIndex = "IX_CountedCatches_TripId_CatchId";

    public DbSet<Trip> Trips => Set<Trip>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Trip>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Id).ValueGeneratedNever();
            e.Property(t => t.SpotName).HasMaxLength(Trip.SpotNameMaxLength);
            // A finish updates the row only while it is still unfinished, so of two finishes that race past the
            // handler's check, the second one fails instead of overwriting the first FinishedAt.
            e.Property(t => t.FinishedAt).IsConcurrencyToken();
            e.OwnsOne(t => t.StartLocation, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("StartLatitude");
                location.Property(l => l.Longitude).HasColumnName("StartLongitude");
            });
            e.OwnsOne(t => t.Conditions, conditions =>
            {
                conditions.Property(c => c.TemperatureC).HasColumnName("ConditionsTemperatureC");
                conditions.Property(c => c.WindSpeedMs).HasColumnName("ConditionsWindSpeedMs");
                conditions.Property(c => c.WindDirectionDeg).HasColumnName("ConditionsWindDirectionDeg");
                conditions.Property(c => c.WeatherCode).HasColumnName("ConditionsWeatherCode");
                conditions.Property(c => c.ObservedAt).HasColumnName("ConditionsObservedAt");
            });

            e.OwnsMany(t => t.CountedCatches, counted =>
            {
                counted.ToTable("CountedCatches");
                counted.WithOwner().HasForeignKey(c => c.TripId);
                // A generated surrogate key: with (TripId, CatchId) as the key, EF would take a newly counted Catch
                // for an existing row and never insert it.
                counted.Property<long>("Id");
                counted.HasKey("Id");
                counted.HasIndex(c => new { c.TripId, c.CatchId })
                    .IsUnique()
                    .HasDatabaseName(OneCountPerCatchIndex);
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
