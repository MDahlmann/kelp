namespace Kelp.Catches.Domain.Catches;

/// <summary>
/// The Species list in its fixed order, each Species' display name, and the one place a Species code is written or
/// read.
/// </summary>
public static class SpeciesCatalog
{
    public static IReadOnlyList<Species> All { get; } = Enum.GetValues<Species>();

    /// <summary>The Species code other services and the client see, such as <c>RainbowTrout</c>.</summary>
    public static string CodeOf(Species species) => species.ToString();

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
    public static Species Parse(string species)
    {
        foreach (var candidate in All)
        {
            if (string.Equals(CodeOf(candidate), species, StringComparison.Ordinal)) return candidate;
        }

        throw new DomainException($"'{species}' is not a Species.", nameof(species));
    }
}
