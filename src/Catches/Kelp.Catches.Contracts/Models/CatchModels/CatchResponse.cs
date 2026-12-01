namespace Kelp.Catches.Contracts.Models.CatchModels;

/// <summary>A logged Catch, as <c>GET /api/catches?tripId=</c> lists it. <see cref="Species"/> is its Species code.</summary>
public record CatchResponse(
    Guid Id,
    Guid TripId,
    Guid AnglerId,
    string Species,
    decimal? LengthCm,
    decimal? WeightKg,
    string? SpotName,
    string? Note,
    DateTimeOffset LoggedAt);
