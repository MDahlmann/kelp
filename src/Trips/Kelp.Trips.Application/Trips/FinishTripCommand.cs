namespace Kelp.Trips.Application.Trips;

/// <summary>
/// Finishes the Angler's own Trip at the server's time. Its handler throws <see cref="KeyNotFoundException"/> for an
/// unknown Trip, <see cref="ForbiddenException"/> for another Angler's, and <see cref="ConflictException"/> if it is
/// already finished.
/// </summary>
public record FinishTripCommand(Guid TripId, Guid AnglerId) : ICommand;
