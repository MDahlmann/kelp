using Kelp.Catches.Domain.KnownTrips;

namespace Kelp.Catches.Application.KnownTrips;

/// <summary>Stores Catches' local copies of Trips.</summary>
public interface IKnownTripRepository
{
    /// <summary>The local copy of the Trip, or <c>null</c> if no Trips event about it has arrived yet.</summary>
    Task<KnownTrip?> GetKnownTripAsync(Guid tripId);

    Task AddKnownTripAsync(KnownTrip knownTrip);

    /// <summary>
    /// Commits the changes. A Trip that a redelivered event added in the instant after the handler's check is refused
    /// by the primary key and silently dropped, so a duplicate is a no-op whichever way it races.
    /// </summary>
    Task SaveChangesAsync();
}
