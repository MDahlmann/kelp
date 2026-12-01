namespace Kelp.Catches.Domain.Catches;

/// <summary>
/// The kind of fish a Catch is, from a fixed list with no "Other". Stored and sent as its name, the Species code
/// (<c>RainbowTrout</c>); <see cref="SpeciesCatalog"/> holds the display names.
/// </summary>
public enum Species
{
    Salmon,
    Perch,
    Pike,
    RainbowTrout,
    SeaTrout,
    BrownTrout,
    Grayling
}
