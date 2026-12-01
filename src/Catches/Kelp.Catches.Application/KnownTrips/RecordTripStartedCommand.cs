namespace Kelp.Catches.Application.KnownTrips;

/// <summary>
/// Records a <c>trip-started</c> event as an active KnownTrip. A redelivered event, or one arriving after the Trip
/// finished, changes nothing.
/// </summary>
public record RecordTripStartedCommand(Guid TripId, Guid AnglerId) : ICommand;
