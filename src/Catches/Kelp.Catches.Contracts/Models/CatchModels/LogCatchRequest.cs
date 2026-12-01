namespace Kelp.Catches.Contracts.Models.CatchModels;

/// <summary>
/// Logs a Catch on the Angler's active Trip. <see cref="Species"/> is a Species code from <c>GET /api/species</c>,
/// such as <c>RainbowTrout</c>; everything after it is optional.
/// </summary>
public record LogCatchRequest(
    Guid TripId,
    string Species,
    decimal? LengthCm,
    decimal? WeightKg,
    string? SpotName,
    string? Note,
    LocationRequest? Location);
