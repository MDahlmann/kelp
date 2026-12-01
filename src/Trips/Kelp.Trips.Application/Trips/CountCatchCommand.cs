namespace Kelp.Trips.Application.Trips;

/// <summary>
/// Counts a <c>catch-logged</c> Catch against its Trip. A redelivered event changes nothing. Its handler throws
/// <see cref="KeyNotFoundException"/> if Trips doesn't know the Trip.
/// </summary>
public record CountCatchCommand(Guid TripId, Guid CatchId) : ICommand;
