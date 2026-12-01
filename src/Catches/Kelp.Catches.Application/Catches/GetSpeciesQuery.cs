using Kelp.Catches.Contracts.Models.CatchModels;

namespace Kelp.Catches.Application.Catches;

/// <summary>Every Species in the fixed list's order, with its display name.</summary>
public record GetSpeciesQuery : IQuery<List<SpeciesResponse>>;
