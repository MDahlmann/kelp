using Kelp.Catches.Domain.Catches;

namespace Kelp.Catches.Domain.Tests.Catches;

public class SpeciesCatalogTests
{
    [Fact]
    public void All_Given_TheFixedList_Then_HasTheSevenSpeciesWithTheirDisplayNames()
    {
        // Act
        var all = SpeciesCatalog.All.Select(s => (s, SpeciesCatalog.DisplayNameOf(s)));

        // Assert
        Assert.Equal(
            [
                (Species.Salmon, "Salmon"),
                (Species.Perch, "Perch"),
                (Species.Pike, "Pike"),
                (Species.RainbowTrout, "Rainbow trout"),
                (Species.SeaTrout, "Sea trout"),
                (Species.BrownTrout, "Brown trout"),
                (Species.Grayling, "Grayling"),
            ],
            all);
    }

    [Theory]
    [InlineData("Pike", Species.Pike)]
    [InlineData("RainbowTrout", Species.RainbowTrout)]
    public void Parse_Given_ASpeciesCode_Then_ReturnsThatSpecies(string code, Species expected)
    {
        // Act
        var species = SpeciesCatalog.Parse(code);

        // Assert
        Assert.Equal(expected, species);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Carp")]
    [InlineData("pike")]
    [InlineData("Rainbow trout")]
    [InlineData("2")]
    [InlineData("Pike,Perch")]
    public void Parse_Given_AnythingButAnExactCode_Then_ThrowDomainException(string code)
    {
        // Act & Assert
        var exception = Assert.Throws<DomainException>(() => SpeciesCatalog.Parse(code));
        Assert.Equal("species", exception.ParamName);
    }
}
