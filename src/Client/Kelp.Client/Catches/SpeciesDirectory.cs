using Kelp.Catches.Contracts.Models.CatchModels;

namespace Kelp.Client.Catches;

/// <summary>
/// The Species list from Catches, for showing a Species code (<c>RainbowTrout</c>) by its display name
/// ("Rainbow trout"). A code missing from the list, or a list that couldn't be loaded, shows the code itself.
/// </summary>
public class SpeciesDirectory
{
    public static readonly SpeciesDirectory Empty = new([]);

    private readonly Dictionary<string, string> _displayNames;

    public SpeciesDirectory(IReadOnlyList<SpeciesResponse> species)
    {
        _displayNames = species.ToDictionary(s => s.Code, s => s.DisplayName);
    }

    public string GetDisplayName(string code) => _displayNames.GetValueOrDefault(code) ?? code;
}
