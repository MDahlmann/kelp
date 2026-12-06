namespace Kelp.Trips.Application.Trips;

/// <summary>
/// Captures the Conditions where and when a Trip started, from its own <c>trip-started</c>. A Trip with no start
/// location, or with Conditions already, is left alone. Its handler throws <see cref="KeyNotFoundException"/> for an
/// unknown Trip and <see cref="ConditionsUnavailableException"/> if Conditions can't answer.
/// </summary>
public record CaptureTripConditionsCommand(Guid TripId) : ICommand;
