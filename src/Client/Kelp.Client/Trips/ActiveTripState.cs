using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.Trips;

/// <summary>
/// The selected Angler's active Trip, if any, which drives the floating button and the banner on every screen. It is
/// reloaded on demand rather than live.
/// </summary>
public class ActiveTripState
{
    private readonly ITripsApi _tripsApi;
    private readonly SelectedAnglerState _selectedAngler;

    public ActiveTripState(ITripsApi tripsApi, SelectedAnglerState selectedAngler)
    {
        _tripsApi = tripsApi;
        _selectedAngler = selectedAngler;
    }

    public ActiveTripResponse? Trip { get; private set; }

    /// <summary>Raised after the active Trip was reloaded.</summary>
    public event Action? Changed;

    /// <summary>Reloads the selected Angler's active Trip. Throws if the Trips service can't be reached.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (_selectedAngler.Angler is not { } angler)
        {
            Trip = null;
        }
        else
        {
            var activeTrips = await _tripsApi.GetActiveTripsAsync(cancellationToken);
            Trip = activeTrips.FirstOrDefault(t => t.AnglerId == angler.Id);
        }

        Changed?.Invoke();
    }
}
