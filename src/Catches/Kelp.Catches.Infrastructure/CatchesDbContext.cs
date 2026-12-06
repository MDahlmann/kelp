using Kelp.Catches.Domain.Catches;
using Kelp.Catches.Domain.KnownTrips;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Catches.Infrastructure;

public class CatchesDbContext(DbContextOptions<CatchesDbContext> options) : DbContext(options)
{
    /// <summary>
    /// The KnownTrips primary key, the Trip's own id. It makes a redelivered <c>trip-started</c> a no-op, so the
    /// repository drops a violation of it.
    /// </summary>
    public const string KnownTripsPrimaryKey = "PK_KnownTrips";

    private const int SpeciesMaxLength = 20;

    public DbSet<Catch> Catches => Set<Catch>();
    public DbSet<KnownTrip> KnownTrips => Set<KnownTrip>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Catch>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).ValueGeneratedNever();
            e.Property(c => c.Species).HasConversion<string>().HasMaxLength(SpeciesMaxLength);
            e.Property(c => c.SpotName).HasMaxLength(Catch.SpotNameMaxLength);
            e.Property(c => c.Note).HasMaxLength(Catch.NoteMaxLength);
            e.OwnsOne(c => c.Location, location =>
            {
                location.Property(l => l.Latitude).HasColumnName("Latitude");
                location.Property(l => l.Longitude).HasColumnName("Longitude");
            });
            e.OwnsOne(c => c.Conditions, conditions =>
            {
                conditions.Property(c => c.TemperatureC).HasColumnName("ConditionsTemperatureC");
                conditions.Property(c => c.WindSpeedMs).HasColumnName("ConditionsWindSpeedMs");
                conditions.Property(c => c.WindDirectionDeg).HasColumnName("ConditionsWindDirectionDeg");
                conditions.Property(c => c.WeatherCode).HasColumnName("ConditionsWeatherCode");
                conditions.Property(c => c.ObservedAt).HasColumnName("ConditionsObservedAt");
            });

            // GET /api/catches reads one Trip's Catches.
            e.HasIndex(c => c.TripId);
        });

        modelBuilder.Entity<KnownTrip>(e =>
        {
            e.HasKey(k => k.TripId).HasName(KnownTripsPrimaryKey);
            e.Property(k => k.TripId).ValueGeneratedNever();
        });

        modelBuilder.AddOutboxMessages();
    }
}
