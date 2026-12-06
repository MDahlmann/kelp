namespace Kelp.Catches.Application.KnownTrips;

/// <summary>
/// Records a <c>trip-finished</c> event: the KnownTrip becomes inactive, and stays so whatever arrives later. A Trip
/// with no local copy yet is stored as finished. A redelivered event changes nothing.
/// </summary>
public record RecordTripFinishedCommand(Guid TripId, Guid AnglerId) : ICommand;
