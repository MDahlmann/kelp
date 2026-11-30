using Kelp.Trips.Domain.Trips;

namespace Kelp.Trips.Application.Trips;

/// <summary>
/// Stores Trips and the events they announce. Events added with <c>AddToOutbox</c> are written by the same
/// <see cref="SaveChangesAsync"/> as the Trip (ADR 0002).
/// </summary>
public interface ITripRepository
{
    /// <summary>Whether the Angler has a Trip that isn't finished.</summary>
    Task<bool> HasActiveTripAsync(Guid anglerId);

    Task AddTripAsync(Trip trip);

    /// <summary>Queues <c>trip-started</c> for the outbox. Nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void AddToOutbox(TripStartedEvent tripStarted);

    /// <summary>
    /// Commits the changes and queued events together. Throws <see cref="ConflictException"/> if the database
    /// refuses a second active Trip for the same Angler.
    /// </summary>
    Task SaveChangesAsync();
}
