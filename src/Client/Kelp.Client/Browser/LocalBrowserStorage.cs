using Microsoft.JSInterop;

namespace Kelp.Client.Browser;

public class LocalBrowserStorage : IBrowserStorage
{
    private readonly IJSRuntime _js;

    public LocalBrowserStorage(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<string?> GetItemAsync(string key)
        => await _js.InvokeAsync<string?>("localStorage.getItem", key);

    public async Task SetItemAsync(string key, string value)
        => await _js.InvokeVoidAsync("localStorage.setItem", key, value);

    public async Task RemoveItemAsync(string key)
        => await _js.InvokeVoidAsync("localStorage.removeItem", key);
}
