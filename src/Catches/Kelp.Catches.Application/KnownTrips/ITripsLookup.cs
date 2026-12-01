using Kelp.Catches.Domain.KnownTrips;

namespace Kelp.Catches.Application.KnownTrips;

/// <summary>
/// Asks Trips about a Trip that Catches has no local copy of yet, for example one whose <c>trip-started</c> hasn't
/// arrived. The call carries the acting Angler's <c>X-Angler-Id</c>.
/// </summary>
public interface ITripsLookup
{
    /// <summary>
    /// The Trip as Trips knows it, as a local copy, or <c>null</c> if Trips doesn't know it. Throws
    /// <see cref="TripsUnavailableException"/> if Trips can't be reached.
    /// </summary>
    Task<KnownTrip?> FindTripAsync(Guid tripId);
}
