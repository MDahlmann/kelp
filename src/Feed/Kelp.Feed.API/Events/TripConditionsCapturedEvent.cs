namespace Kelp.Feed.API.Events;

/// <summary>
/// Feed's own copy of the <c>trip-conditions-captured</c> event (ADR 0003). It must match
/// <c>contracts/events/trip-conditions-captured.json</c>.
/// </summary>
public record TripConditionsCapturedEvent(Guid TripId, CapturedConditions Conditions);
