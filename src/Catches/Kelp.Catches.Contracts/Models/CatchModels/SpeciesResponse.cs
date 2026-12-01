namespace Kelp.Catches.Contracts.Models.CatchModels;

/// <summary>One Species a Catch can be: its code (<c>RainbowTrout</c>) and its display name ("Rainbow trout").</summary>
public record SpeciesResponse(string Code, string DisplayName);
