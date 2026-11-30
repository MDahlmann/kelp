using Kelp.Client.Browser;

namespace Kelp.Client.Tests.Browser;

/// <summary>Stands in for <c>localStorage</c>. Sharing one instance between two states simulates a page reload.</summary>
public class InMemoryBrowserStorage : IBrowserStorage
{
    public Dictionary<string, string> Items { get; } = [];

    public Task<string?> GetItemAsync(string key)
        => Task.FromResult(Items.TryGetValue(key, out var value) ? value : null);

    public Task SetItemAsync(string key, string value)
    {
        Items[key] = value;
        return Task.CompletedTask;
    }

    public Task RemoveItemAsync(string key)
    {
        Items.Remove(key);
        return Task.CompletedTask;
    }
}
