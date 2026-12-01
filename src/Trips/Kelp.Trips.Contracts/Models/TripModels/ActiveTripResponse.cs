namespace Kelp.Trips.Contracts.Models.TripModels;

/// <summary>
/// One Angler's active Trip, as listed by <c>GET /api/trips/active</c>. <see cref="CatchCount"/> is how many distinct
/// Catches Trips has heard of, so it may trail a Catch logged a moment ago.
/// </summary>
public record ActiveTripResponse(Guid AnglerId, Guid TripId, string? SpotName, DateTimeOffset StartedAt, int CatchCount);
