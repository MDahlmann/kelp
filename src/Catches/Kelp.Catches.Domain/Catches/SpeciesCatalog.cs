namespace Kelp.Catches.Domain.Catches;

/// <summary>
/// The Species list in its fixed order, each Species' display name, and the one place a Species code from outside is
/// read.
/// </summary>
public static class SpeciesCatalog
{
    public static IReadOnlyList<Species> All { get; } = Enum.GetValues<Species>();

    public static string DisplayNameOf(Species species) => species switch
    {
        Species.Salmon => "Salmon",
        Species.Perch => "Perch",
        Species.Pike => "Pike",
        Species.RainbowTrout => "Rainbow trout",
        Species.SeaTrout => "Sea trout",
        Species.BrownTrout => "Brown trout",
        Species.Grayling => "Grayling",
        _ => throw new ArgumentOutOfRangeException(nameof(species), species, null)
    };

    /// <summary>
    /// Reads a Species code such as <c>RainbowTrout</c>. Only an exact code is a Species: unlike
    /// <see cref="Enum.Parse{TEnum}(string)"/>, numbers, other casing and display names are refused.
    /// </summary>
    public static Species Parse(string code)
    {
        foreach (var species in All)
        {
            if (string.Equals(species.ToString(), code, StringComparison.Ordinal)) return species;
        }

        throw new DomainException($"'{code}' is not a Species.", "species");
    }
}
