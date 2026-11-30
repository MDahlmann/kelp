using Kelp.Client.Trips;
using Microsoft.AspNetCore.Components;
using Refit;

namespace Kelp.Client.Layout;

/// <summary>
/// The floating button and active-Trip banner shown on every screen, and the Start Trip panel the button opens.
/// </summary>
public partial class TripActions : IDisposable
{
    // The banner shows whole minutes, so redrawing twice a minute keeps its duration current.
    private static readonly TimeSpan DurationRefreshInterval = TimeSpan.FromSeconds(30);

    [Inject] private ActiveTripState ActiveTrip { get; set; } = null!;

    private Timer? _durationTimer;
    private bool _isPanelOpen;
    private bool _loadFailed;

    protected override async Task OnInitializedAsync()
    {
        ActiveTrip.Changed += HandleActiveTripChanged;
        _durationTimer = new Timer(_ => InvokeAsync(StateHasChanged), null, DurationRefreshInterval, DurationRefreshInterval);
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            await ActiveTrip.RefreshAsync();
            _loadFailed = false;
        }
        catch (Exception ex) when (ex is ApiException or HttpRequestException)
        {
            _loadFailed = true;
        }
    }

    private void HandleOpenPanel() => _isPanelOpen = true;

    // Reloads however the panel closed: after a start the banner appears, and after a 409 it shows the Trip that
    // was already running.
    private async Task HandleClosePanelAsync()
    {
        _isPanelOpen = false;
        await LoadAsync();
    }

    private void HandleActiveTripChanged() => InvokeAsync(StateHasChanged);

    public void Dispose()
    {
        ActiveTrip.Changed -= HandleActiveTripChanged;
        _durationTimer?.Dispose();
    }
}
