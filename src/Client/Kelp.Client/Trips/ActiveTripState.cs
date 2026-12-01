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
    /// <summary>How many times <see cref="RefreshAfterCatchLoggedAsync"/> reads again while the count hasn't moved.</summary>
    public const int CatchCountAttempts = 5;

    // Trips counts a Catch once catch-logged reaches it through Catches' outbox, which is polled every second.
    private static readonly TimeSpan CatchCountRetryDelay = TimeSpan.FromSeconds(1);

    private readonly ITripsApi _tripsApi;
    private readonly SelectedAnglerState _selectedAngler;
    private readonly TimeProvider _timeProvider;

    public ActiveTripState(ITripsApi tripsApi, SelectedAnglerState selectedAngler, TimeProvider timeProvider)
    {
        _tripsApi = tripsApi;
        _selectedAngler = selectedAngler;
        _timeProvider = timeProvider;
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

    /// <summary>
    /// Reloads after the Angler logged a Catch on their active Trip. Trips counts the Catch a moment later, so this
    /// reads again, a second apart, until the count goes up or the Trip is no longer active, at most
    /// <see cref="CatchCountAttempts"/> more times. Throws if the Trips service can't be reached.
    /// </summary>
    public async Task RefreshAfterCatchLoggedAsync(CancellationToken cancellationToken = default)
    {
        var before = Trip;
        await RefreshAsync(cancellationToken);

        for (var attempt = 0; attempt < CatchCountAttempts && HasCatchCountToCatchUp(before); attempt++)
        {
            await Task.Delay(CatchCountRetryDelay, _timeProvider, cancellationToken);
            await RefreshAsync(cancellationToken);
        }
    }

    private bool HasCatchCountToCatchUp(ActiveTripResponse? before)
        => before is not null
           && Trip is { } trip
           && trip.TripId == before.TripId
           && trip.CatchCount <= before.CatchCount;
}
