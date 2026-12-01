namespace Kelp.Trips.Domain.Trips;

/// <summary>
/// A Catch counted against its Trip. A Trip's CatchCount is the size of its set of these, so a redelivered
/// <c>catch-logged</c> can't count the same Catch twice.
/// </summary>
public record CountedCatch(Guid TripId, Guid CatchId);
