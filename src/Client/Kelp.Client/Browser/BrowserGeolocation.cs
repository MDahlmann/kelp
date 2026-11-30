using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.JSInterop;

namespace Kelp.Client.Browser;

public class BrowserGeolocation : IBrowserGeolocation, IAsyncDisposable
{
    // Long enough for a GPS fix, short enough that an unanswered permission prompt doesn't hold up the start for long.
    private const int TimeoutMilliseconds = 10_000;

    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;

    public BrowserGeolocation(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<LocationRequest?> GetCurrentLocationAsync()
    {
        try
        {
            _module ??= await _js.InvokeAsync<IJSObjectReference>("import", "./js/geolocation.js");
            return await _module.InvokeAsync<LocationRequest?>("getCurrentLocation", TimeoutMilliseconds);
        }
        catch (JSException)
        {
            return null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module != null) await _module.DisposeAsync();
    }
}
