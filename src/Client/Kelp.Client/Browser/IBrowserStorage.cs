namespace Kelp.Client.Browser;

/// <summary>
/// The browser's <c>localStorage</c>, behind an interface so the state that uses it can be tested without a browser.
/// </summary>
public interface IBrowserStorage
{
    /// <summary>Returns the stored value, or <c>null</c> if nothing is stored under <paramref name="key"/>.</summary>
    Task<string?> GetItemAsync(string key);

    Task SetItemAsync(string key, string value);

    Task RemoveItemAsync(string key);
}
