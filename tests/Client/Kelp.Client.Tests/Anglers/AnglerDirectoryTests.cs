using Kelp.Client.Anglers;

namespace Kelp.Client.Tests.Anglers;

public class AnglerDirectoryTests
{
    private static readonly Guid JonasId = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");

    [Fact]
    public void GetDisplayName_Given_KnownAnglerId_Then_ReturnsTheirName()
    {
        // Arrange
        var directory = new AnglerDirectory([
            new AnglerViewModel(Guid.Parse("0e7d4a91-3c52-4b8e-a6f0-91d2b7c3e845"), "Sofie"),
            new AnglerViewModel(JonasId, "Jonas"),
        ]);

        // Act
        var name = directory.GetDisplayName(JonasId);

        // Assert
        Assert.Equal("Jonas", name);
    }

    [Fact]
    public void GetDisplayName_Given_UnknownAnglerId_Then_ReturnsUnknownAngler()
    {
        // Arrange
        var directory = new AnglerDirectory([new AnglerViewModel(JonasId, "Jonas")]);

        // Act
        var name = directory.GetDisplayName(Guid.Parse("9d0e2b44-1a6c-4f3e-8b57-c4a1e9f2d063"));

        // Assert
        Assert.Equal("Unknown Angler", name);
    }

    [Fact]
    public void FromJson_Given_TheShippedAnglersJson_Then_HasFourAnglersWithDistinctIds()
    {
        // Arrange
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "anglers.json"));

        // Act
        var directory = AnglerDirectory.FromJson(json);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(["Mikkel", "Jonas", "Sofie", "Anders"], directory.All.Select(a => a.Name));
            Assert.Equal(4, directory.All.Select(a => a.Id).Distinct().Count());
            Assert.DoesNotContain(Guid.Empty, directory.All.Select(a => a.Id));
        });
    }
}
