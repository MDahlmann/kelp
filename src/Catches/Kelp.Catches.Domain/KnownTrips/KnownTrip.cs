namespace Kelp.Catches.Domain.KnownTrips;

/// <summary>
/// Catches' local copy of a Trip: just enough to check a Catch against without calling Trips. It is built from the
/// Trips events. A finished Trip stays finished, so a late <c>trip-started</c> never makes it active again.
/// </summary>
public class KnownTrip
{
    public Guid TripId { get; init; }
    public Guid AnglerId { get; private set; }
    public bool IsActive { get; private set; }

    // Parameterless constructor for EF purposes
    private KnownTrip() { }

    private KnownTrip(Guid tripId, Guid anglerId, bool isActive)
    {
        if (tripId == Guid.Empty) throw new DomainException("A Trip needs an id.", nameof(tripId));
        if (anglerId == Guid.Empty) throw new DomainException("A Trip needs an Angler.", nameof(anglerId));

        TripId = tripId;
        AnglerId = anglerId;
        IsActive = isActive;
    }

    /// <summary>A Trip that Trips announced as started. Its id is Trips' id.</summary>
    public static KnownTrip Started(Guid tripId, Guid anglerId) => new(tripId, anglerId, isActive: true);

    /// <summary>
    /// A Trip that Trips announced as finished, or reported finished when asked, before Catches had a copy of it.
    /// </summary>
    public static KnownTrip Finished(Guid tripId, Guid anglerId) => new(tripId, anglerId, isActive: false);

    public void Finish() => IsActive = false;
}
