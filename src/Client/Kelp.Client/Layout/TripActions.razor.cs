using Kelp.Client.Trips;
using Microsoft.AspNetCore.Components;

namespace Kelp.Client.Layout;

/// <summary>
/// The floating button and active-Trip banner shown on every screen, and the panel the button opens: Start Trip, or
/// Log Catch while the Angler has an active Trip.
/// </summary>
public partial class TripActions : IDisposable
{
    // The banner shows whole minutes, so redrawing twice a minute keeps its duration current.
    private static readonly TimeSpan DurationRefreshInterval = TimeSpan.FromSeconds(30);

    [Inject] private ActiveTripState ActiveTrip { get; set; } = null!;

    private TripActionsViewModel Actions => TripActionsViewModel.From(ActiveTrip.Trip, DateTimeOffset.UtcNow);

    private Timer? _durationTimer;
    private bool _isPanelOpen;
    private bool _loadFailed;
    private bool _catchLogged;

    protected override async Task OnInitializedAsync()
    {
        ActiveTrip.Changed += HandleActiveTripChanged;
        _durationTimer = new Timer(_ => InvokeAsync(StateHasChanged), null, DurationRefreshInterval, DurationRefreshInterval);
        await LoadAsync();
    }

    private Task LoadAsync() => LoadAsync(() => ActiveTrip.RefreshAsync());

    private async Task LoadAsync(Func<Task> refresh)
    {
        try
        {
            await refresh();
            _loadFailed = false;
        }
        // Any failure shows the notice with Try again, rather than escaping and breaking the layout.
        catch (Exception)
        {
            _loadFailed = true;
        }
    }

    private async Task HandleRetryAsync() => await LoadAsync();

    private void HandleOpenPanel() => _isPanelOpen = true;

    private void HandleCatchLogged() => _catchLogged = true;

    // Reloads however the panel closed: after a start the banner appears, after a Start Trip 409 it shows the Trip
    // that was already running, and after a Log Catch 409 the finished Trip's banner goes away. After a logged Catch
    // it keeps reading until Trips has counted it, so the banner's count catches up.
    private async Task HandleClosePanelAsync()
    {
        _isPanelOpen = false;

        if (_catchLogged)
        {
            _catchLogged = false;
            await LoadAsync(() => ActiveTrip.RefreshAfterCatchLoggedAsync());
        }
        else
        {
            await LoadAsync();
        }
    }

    private void HandleActiveTripChanged() => InvokeAsync(StateHasChanged);

    public void Dispose()
    {
        ActiveTrip.Changed -= HandleActiveTripChanged;
        _durationTimer?.Dispose();
    }
}
