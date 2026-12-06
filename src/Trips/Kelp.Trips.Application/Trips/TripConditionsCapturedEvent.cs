using Kelp.Trips.Domain.Trips;

namespace Kelp.Trips.Application.Trips;

/// <summary>
/// The <c>trip-conditions-captured</c> event. Subscribers keep their own copies, so it must match
/// <c>contracts/events/trip-conditions-captured.json</c>.
/// </summary>
public record TripConditionsCapturedEvent(Guid TripId, Conditions Conditions);
