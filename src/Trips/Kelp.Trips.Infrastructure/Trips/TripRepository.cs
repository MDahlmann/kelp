using Kelp.ServiceDefaults.Outbox;
using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Domain.Trips;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Kelp.Trips.Infrastructure.Trips;

public class TripRepository : ITripRepository
{
    private const string TripStartedTopic = "trip-started";
    private const string TripFinishedTopic = "trip-finished";
    private const string TripConditionsCapturedTopic = "trip-conditions-captured";

    private readonly TripsDbContext _db;

    public TripRepository(TripsDbContext db)
    {
        _db = db;
    }

    public async Task<bool> HasActiveTripAsync(Guid anglerId)
        => await _db.Trips.AnyAsync(t => t.AnglerId == anglerId && t.FinishedAt == null);

    public async Task<Trip?> GetByIdAsync(Guid id)
        => await _db.Trips.SingleOrDefaultAsync(t => t.Id == id);

    public async Task AddTripAsync(Trip trip)
        => await _db.Trips.AddAsync(trip);

    public void AddToOutbox(TripStartedEvent tripStarted)
        => _db.AddToOutbox(TripStartedTopic, tripStarted);

    public void AddToOutbox(TripFinishedEvent tripFinished)
        => _db.AddToOutbox(TripFinishedTopic, tripFinished);

    public void AddToOutbox(TripConditionsCapturedEvent tripConditionsCaptured)
        => _db.AddToOutbox(TripConditionsCapturedTopic, tripConditionsCaptured);

    public async Task SaveChangesAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: TripsDbContext.OneActiveTripPerAnglerIndex
        })
        {
            throw new ConflictException(StartTripMessages.AlreadyActive);
        }
        // FinishedAt is the only concurrency token, so this is always a second finish of the same Trip.
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(FinishTripMessages.AlreadyFinished);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: TripsDbContext.OneCountPerCatchIndex
        })
        {
            // The same catch-logged, delivered twice at once, raced past the handler's check: the first count stands.
            _db.ChangeTracker.Clear();
        }
    }
}
