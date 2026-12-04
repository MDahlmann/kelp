using System.Net;
using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Trips;
using Microsoft.AspNetCore.Components;
using Refit;

namespace Kelp.Client.Pages.Trips;

/// <summary>
/// Any Angler's Trip with its Catches, only looked at. The selected Angler's own active Trip shows as the Active Trip
/// screen, and reloads when the Angler logs a Catch on it from the floating button.
/// </summary>
public partial class TripDetailPage : IDisposable
{
    private const string LoadingTitle = "Trip";
    private const string NotFoundMessage = "This Trip doesn't exist.";
    private const string RefusedMessage = "You can't see this Trip.";
    private const string LoadFailedMessage = "Couldn't load the Trip. Check your connection and try again.";

    [Inject] private IViewsApi ViewsApi { get; set; } = null!;
    [Inject] private ICatchesApi CatchesApi { get; set; } = null!;
    [Inject] private SelectedAnglerState SelectedAngler { get; set; } = null!;
    [Inject] private AnglerDirectory Anglers { get; set; } = null!;
    [Inject] private ActiveTripState ActiveTrip { get; set; } = null!;

    [Parameter] public Guid TripId { get; set; }

    private TripDetailResponse? _response;
    private SpeciesDirectory _species = SpeciesDirectory.Empty;
    private bool _isLoading;
    private string? _errorMessage;
    private bool _canRetry;

    // Built on every render, so Species are named once their list arrives, whichever load finishes first.
    private TripDetailViewModel? Detail => _response is null
        ? null
        : TripDetailViewModel.From(_response, SelectedAngler.Angler?.Id, Anglers, _species);

    private string Title => Detail?.Title ?? LoadingTitle;

    protected override void OnInitialized()
    {
        ActiveTrip.Changed += HandleActiveTripChanged;
    }

    protected override async Task OnParametersSetAsync()
    {
        _response = null;
        await Task.WhenAll(LoadAsync(), LoadSpeciesAsync());
    }

    private async Task LoadAsync()
    {
        _isLoading = true;
        _errorMessage = null;

        try
        {
            _response = await ViewsApi.GetTripDetailAsync(TripId);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            _errorMessage = NotFoundMessage;
            _canRetry = false;
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            _errorMessage = RefusedMessage;
            _canRetry = false;
        }
        // Any other failure shows the notice with Try again, rather than escaping and breaking the page.
        catch (Exception)
        {
            _errorMessage = LoadFailedMessage;
            _canRetry = true;
        }
        finally
        {
            _isLoading = false;
        }
    }

    // Only for showing Species by name: without the list a Catch shows its Species code, so a failure is no notice.
    private async Task LoadSpeciesAsync()
    {
        try
        {
            _species = new SpeciesDirectory(await CatchesApi.GetSpeciesAsync());
        }
        catch (Exception)
        {
            _species = SpeciesDirectory.Empty;
        }
    }

    private async Task HandleRetryAsync() => await LoadAsync();

    // The floating button logs Catches on the active Trip, and ActiveTripState reloads after each one, so the Active
    // Trip screen reloads with it to show the new Catch.
    private void HandleActiveTripChanged()
    {
        if (Detail?.IsActiveTrip != true) return;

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
