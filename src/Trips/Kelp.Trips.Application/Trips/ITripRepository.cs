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

    /// <summary>The Trip with its counted Catches, or <c>null</c> if there is none.</summary>
    Task<Trip?> GetByIdAsync(Guid id);

    Task AddTripAsync(Trip trip);

    /// <summary>Queues <c>trip-started</c> for the outbox. Nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void AddToOutbox(TripStartedEvent tripStarted);

    /// <summary>Queues <c>trip-finished</c> for the outbox. Nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void AddToOutbox(TripFinishedEvent tripFinished);

    /// <summary>Queues <c>trip-conditions-captured</c> for the outbox. Nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void AddToOutbox(TripConditionsCapturedEvent tripConditionsCaptured);

    /// <summary>
    /// Commits the changes and queued events together. Throws <see cref="ConflictException"/> if the database
    /// refuses a second active Trip for the same Angler, or a finish of a Trip that another request finished in the
    /// instant after the handler's check. A Catch that a redelivered event counted in the instant after
    /// the handler's check is refused by the database and silently dropped, so a duplicate is a no-op.
    /// </summary>
    Task SaveChangesAsync();
}
