using Kelp.Catches.Contracts.Models.CatchModels;

namespace Kelp.Catches.Application.Catches;

/// <summary>Logs a Catch on the Angler's active Trip and returns its id. <see cref="Species"/> is a Species code.</summary>
public record LogCatchCommand(
    Guid AnglerId,
    Guid TripId,
    string Species,
    decimal? LengthCm,
    decimal? WeightKg,
    string? SpotName,
    string? Note,
    LocationRequest? Location) : ICommand<Guid>;
