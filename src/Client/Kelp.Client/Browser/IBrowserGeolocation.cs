using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.Browser;

/// <summary>
/// The browser's Geolocation API. A location is always optional, so anything that stops it (denied access, no
/// support, a timeout) gives <c>null</c> rather than an error.
/// </summary>
public interface IBrowserGeolocation
{
    Task<LocationRequest?> GetCurrentLocationAsync();
}
