using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Domain.KnownTrips;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kelp.Catches.Infrastructure.KnownTrips;

public class KnownTripRepository : IKnownTripRepository
{
    private readonly CatchesDbContext _db;

    public KnownTripRepository(CatchesDbContext db)
    {
        _db = db;
    }

    public async Task<KnownTrip?> GetKnownTripAsync(Guid tripId)
        => await _db.KnownTrips.SingleOrDefaultAsync(k => k.TripId == tripId);

    public async Task AddKnownTripAsync(KnownTrip knownTrip)
        => await _db.KnownTrips.AddAsync(knownTrip);

    public async Task SaveChangesAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: CatchesDbContext.KnownTripsPrimaryKey
        })
        {
            // The same event, delivered twice at once, raced past the handler's check: the first one's copy stands.
            _db.ChangeTracker.Clear();
        }
    }
}
