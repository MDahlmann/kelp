using Kelp.Client.Anglers;
using Kelp.Client.Tests.Browser;

namespace Kelp.Client.Tests.Anglers;

public class SelectedAnglerStateTests
{
    private static readonly AnglerViewModel Jonas = new(Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13"), "Jonas");
    private static readonly AnglerViewModel Sofie = new(Guid.Parse("0e7d4a91-3c52-4b8e-a6f0-91d2b7c3e845"), "Sofie");

    private readonly InMemoryBrowserStorage _storage = new();
    private readonly AnglerDirectory _directory = new([Jonas, Sofie]);

    [Fact]
    public async Task InitializeAsync_Given_NothingStored_Then_NoAnglerIsSelected()
    {
        // Arrange
        var state = new SelectedAnglerState(_storage, _directory);

        // Act
        await state.InitializeAsync();

        // Assert
        Assert.Null(state.Angler);
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("9d0e2b44-1a6c-4f3e-8b57-c4a1e9f2d063")]
    public async Task InitializeAsync_Given_StoredIdIsNotAKnownAngler_Then_NoAnglerIsSelected(string storedId)
    {
        // Arrange
        _storage.Items[SelectedAnglerState.StorageKey] = storedId;
        var state = new SelectedAnglerState(_storage, _directory);

        // Act
        await state.InitializeAsync();

        // Assert
        Assert.Null(state.Angler);
    }

    [Fact]
    public async Task SelectAsync_Given_PageIsReloaded_Then_TheChosenAnglerIsStillSelected()
    {
        // Arrange
        var beforeReload = new SelectedAnglerState(_storage, _directory);
        await beforeReload.InitializeAsync();
        await beforeReload.SelectAsync(Jonas);
        var afterReload = new SelectedAnglerState(_storage, _directory);

        // Act
        await afterReload.InitializeAsync();

        // Assert
        Assert.Equal(Jonas, afterReload.Angler);
    }

    [Fact]
    public async Task ClearAsync_Given_AnAnglerIsSelected_Then_NoAnglerIsSelectedAfterReload()
    {
        // Arrange
        var beforeReload = new SelectedAnglerState(_storage, _directory);
        await beforeReload.SelectAsync(Jonas);

        // Act
        await beforeReload.ClearAsync();
        var afterReload = new SelectedAnglerState(_storage, _directory);
        await afterReload.InitializeAsync();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Null(beforeReload.Angler);
            Assert.Null(afterReload.Angler);
        });
    }

    [Fact]
    public async Task SelectAsync_Given_AListener_Then_RaisesChanged()
    {
        // Arrange
        var state = new SelectedAnglerState(_storage, _directory);
        var raised = 0;
        state.Changed += () => raised++;

        // Act
        await state.SelectAsync(Sofie);

        // Assert
        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task ClearAsync_Given_AListener_Then_RaisesChanged()
    {
        // Arrange
        var state = new SelectedAnglerState(_storage, _directory);
        await state.SelectAsync(Sofie);
        var raised = 0;
        state.Changed += () => raised++;

        // Act
        await state.ClearAsync();

        // Assert
        Assert.Equal(1, raised);
    }
}
