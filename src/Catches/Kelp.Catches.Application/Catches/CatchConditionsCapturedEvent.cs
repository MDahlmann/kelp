using Kelp.Catches.Domain.Catches;

namespace Kelp.Catches.Application.Catches;

/// <summary>
/// The <c>catch-conditions-captured</c> event. Subscribers keep their own copies, so it must match
/// <c>contracts/events/catch-conditions-captured.json</c>.
/// </summary>
public record CatchConditionsCapturedEvent(Guid CatchId, Conditions Conditions);
