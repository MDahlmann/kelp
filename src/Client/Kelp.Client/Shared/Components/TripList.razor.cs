using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.AspNetCore.Components;

namespace Kelp.Client.Shared.Components;

/// <summary>
/// One Angler's Trips, newest first, for My Trips and an Angler's Trips. It loads when opened, not live, and reloads
/// after the selected Angler starts or finishes a Trip or logs a Catch, which <see cref="ActiveTripState"/> reports.
/// </summary>
public partial class TripList : IDisposable
{
    private const string LoadFailedMessage = "Couldn't load the Trips. Check your connection and try again.";

    [Inject] private ITripsApi TripsApi { get; set; } = null!;
    [Inject] private SelectedAnglerState SelectedAngler { get; set; } = null!;
    [Inject] private ActiveTripState ActiveTrip { get; set; } = null!;

    [Parameter, EditorRequired] public Guid AnglerId { get; set; }

    [Parameter, EditorRequired] public string EmptyText { get; set; } = "";

    private List<TripResponse>? _trips;
    private bool _isLoading;
    private string? _errorMessage;

    private IEnumerable<TripListItemViewModel> Trips
        => (_trips ?? []).Select(t => TripListItemViewModel.From(t, SelectedAngler.Angler?.Id));

    protected override void OnInitialized()
    {
        ActiveTrip.Changed += HandleActiveTripChanged;
    }

    protected override async Task OnParametersSetAsync()
    {
        _trips = null;
        await LoadAsync();
    }

    // Any failure shows the notice with Try again, rather than escaping and breaking the page.
    private async Task LoadAsync()
    {
        _isLoading = true;
        _errorMessage = null;

        try
        {
            _trips = await TripsApi.GetAnglerTripsAsync(AnglerId);
        }
        catch (Exception)
        {
            _errorMessage = LoadFailedMessage;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task HandleRetryAsync() => await LoadAsync();

    // Only the selected Angler's own actions change ActiveTripState, so only their own list reloads with it.
    private void HandleActiveTripChanged()
    {
        if (AnglerId != SelectedAngler.Angler?.Id) return;

        _ = InvokeAsync(async () =>
        {
            await LoadAsync();
            StateHasChanged();
        });
    }

    // Shown in the browser's own time zone, which WebAssembly reports as the local one.
    private static string FormatTime(DateTimeOffset time) => time.ToLocalTime().ToString("d MMM, HH:mm");

    public void Dispose()
    {
        ActiveTrip.Changed -= HandleActiveTripChanged;
    }
}
