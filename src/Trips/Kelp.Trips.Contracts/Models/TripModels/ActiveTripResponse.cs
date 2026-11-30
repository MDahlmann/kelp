namespace Kelp.Trips.Contracts.Models.TripModels;

/// <summary>One Angler's active Trip, as listed by <c>GET /api/trips/active</c>.</summary>
public record ActiveTripResponse(Guid AnglerId, Guid TripId, string? SpotName, DateTimeOffset StartedAt);
