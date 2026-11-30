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

    private readonly TripsDbContext _db;

    public TripRepository(TripsDbContext db)
    {
        _db = db;
    }

    public async Task<bool> HasActiveTripAsync(Guid anglerId)
        => await _db.Trips.AnyAsync(t => t.AnglerId == anglerId && t.FinishedAt == null);

    public async Task AddTripAsync(Trip trip)
        => await _db.Trips.AddAsync(trip);

    public void AddToOutbox(TripStartedEvent tripStarted)
        => _db.AddToOutbox(TripStartedTopic, tripStarted);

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
    }
}
