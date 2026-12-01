using Kelp.Catches.Contracts.Models.CatchModels;

namespace Kelp.Catches.Application.Catches;

/// <summary>A Trip's Catches, oldest first. A Trip with none, or one Catches doesn't know, gives an empty list.</summary>
public record GetCatchesQuery(Guid TripId) : IQuery<List<CatchResponse>>;
