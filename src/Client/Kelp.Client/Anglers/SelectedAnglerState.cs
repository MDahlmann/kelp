using Kelp.Client.Browser;

namespace Kelp.Client.Anglers;

/// <summary>
/// Which Angler is using this browser. The choice is kept in <c>localStorage</c>, so reopening the app skips the
/// "Who's fishing?" picker.
/// </summary>
public class SelectedAnglerState
{
    public const string StorageKey = "kelp.selectedAnglerId";

    private readonly IBrowserStorage _storage;
    private readonly AnglerDirectory _directory;

    public SelectedAnglerState(IBrowserStorage storage, AnglerDirectory directory)
    {
        _storage = storage;
        _directory = directory;
    }

    public AnglerViewModel? Angler { get; private set; }

    /// <summary>Raised after an Angler is picked or the choice is cleared.</summary>
    public event Action? Changed;

    public async Task InitializeAsync()
    {
        var storedId = await _storage.GetItemAsync(StorageKey);
        if (!Guid.TryParse(storedId, out var anglerId)) return;

        Angler = _directory.Find(anglerId);
    }

    public async Task SelectAsync(AnglerViewModel angler)
    {
        await _storage.SetItemAsync(StorageKey, angler.Id.ToString());
        Angler = angler;
        Changed?.Invoke();
    }

    public async Task ClearAsync()
    {
        await _storage.RemoveItemAsync(StorageKey);
        Angler = null;
        Changed?.Invoke();
    }
}
