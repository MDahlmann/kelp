namespace Kelp.Catches.Application.Catches;

/// <summary>
/// Captures the Conditions where and when a Catch was logged, from its own <c>catch-logged</c>. A Catch with no
/// location, or with Conditions already, is left alone. Its handler throws <see cref="KeyNotFoundException"/> for an
/// unknown Catch and <see cref="ConditionsUnavailableException"/> if Conditions can't answer.
/// </summary>
public record CaptureCatchConditionsCommand(Guid CatchId) : ICommand;
