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
/// screen, which reloads when the Angler logs a Catch on it from the floating button and can finish the Trip.
/// </summary>
public partial class TripDetailPage : IDisposable
{
    private const string LoadingTitle = "Trip";
    private const string NotFoundMessage = "This Trip doesn't exist.";
    private const string RefusedMessage = "You can't see this Trip.";
    private const string LoadFailedMessage = "Couldn't load the Trip. Check your connection and try again.";
    // Trips explains a 403 and a 409 in its problem details, so these only show if a response arrives without them.
    private const string NotYoursFallbackMessage = "You can only finish your own Trip.";
    private const string AlreadyFinishedFallbackMessage = "This Trip has already been finished.";
    private const string FinishFailedMessage = "Your Trip couldn't be finished. Check your connection and try again.";
    private const string ActiveTripRefreshFailedMessage = "Your Trip is finished, but the banner couldn't be updated. Reload the page to refresh it.";

    [Inject] private IViewsApi ViewsApi { get; set; } = null!;
    [Inject] private ICatchesApi CatchesApi { get; set; } = null!;
    [Inject] private ITripsApi TripsApi { get; set; } = null!;
    [Inject] private SelectedAnglerState SelectedAngler { get; set; } = null!;
    [Inject] private AnglerDirectory Anglers { get; set; } = null!;
    [Inject] private ActiveTripState ActiveTrip { get; set; } = null!;

    [Parameter] public Guid TripId { get; set; }

    private TripDetailResponse? _response;
    private SpeciesDirectory _species = SpeciesDirectory.Empty;
    private bool _isLoading;
    private string? _errorMessage;
    private bool _canRetry;
    private bool _isConfirmingFinish;
    private bool _isFinishing;
    private string? _finishErrorMessage;
    private string? _finishNotice;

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
        _finishNotice = null;
        _isConfirmingFinish = false;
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

    private void HandleOpenFinishConfirm()
    {
        _finishErrorMessage = null;
        _isConfirmingFinish = true;
    }

    private void HandleCancelFinish() => _isConfirmingFinish = false;

    private async Task HandleConfirmFinishAsync()
    {
        _isFinishing = true;
        _finishErrorMessage = null;

        try
        {
            await TripsApi.FinishTripAsync(TripId);
        }
        // Already finished, by a double tap or another browser: the Trip ends up finished either way, so the screen
        // carries on as after a finish, with the reason shown.
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            _finishNotice = (ex as ValidationApiException)?.Content?.Detail ?? AlreadyFinishedFallbackMessage;
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
        {
            _finishErrorMessage = (ex as ValidationApiException)?.Content?.Detail ?? NotYoursFallbackMessage;
            return;
        }
        // Any other failure, not only network ones: an exception that escaped here would leave the sheet stuck on
        // "Finishing…" with nothing on screen.
        catch (Exception)
        {
            _finishErrorMessage = FinishFailedMessage;
            return;
        }
        finally
        {
            _isFinishing = false;
        }

        _isConfirmingFinish = false;
        await LoadAsync();
        await RefreshActiveTripAsync();
    }

    // Takes the banner away and turns the floating button back into Start Trip. The detail is reloaded first, so it is
    // no longer the Active Trip and the Changed this raises doesn't reload it a second time.
    private async Task RefreshActiveTripAsync()
    {
        try
        {
            await ActiveTrip.RefreshAsync();
        }
        catch (Exception)
        {
            _finishNotice = ActiveTripRefreshFailedMessage;
        }
    }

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
