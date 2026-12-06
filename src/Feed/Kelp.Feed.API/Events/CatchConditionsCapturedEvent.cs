namespace Kelp.Feed.API.Events;

/// <summary>
/// Feed's own copy of the <c>catch-conditions-captured</c> event (ADR 0003). It must match
/// <c>contracts/events/catch-conditions-captured.json</c>.
/// </summary>
public record CatchConditionsCapturedEvent(Guid CatchId, CapturedConditions Conditions);
