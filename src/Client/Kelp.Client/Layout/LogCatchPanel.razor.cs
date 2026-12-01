using System.Net;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Client.Browser;
using Kelp.Client.Catches;
using Kelp.Client.RefitInterfaces;
using Microsoft.AspNetCore.Components;
using Refit;

namespace Kelp.Client.Layout;

/// <summary>
/// The slide-up panel that logs a Catch on the Angler's active Trip: a Species, then an optional length, weight, Spot
/// name and note, plus the browser's location when it gives one.
/// </summary>
public partial class LogCatchPanel
{
    private const string RefusedFallbackMessage = "This Catch can't be logged on the Trip.";
    private const string FailedMessage = "Your Catch couldn't be logged. Check your connection and try again.";

    [Inject] private ICatchesApi CatchesApi { get; set; } = null!;
    [Inject] private IBrowserGeolocation Geolocation { get; set; } = null!;

    [Parameter, EditorRequired] public Guid TripId { get; set; }

    /// <summary>
    /// The Trip's Spot name, shown as the Spot name field's placeholder only. A blank field logs the Catch without one.
    /// </summary>
    [Parameter] public string? TripSpotName { get; set; }

    /// <summary>Raised when a Catch was logged, just before the panel closes.</summary>
    [Parameter] public EventCallback OnCatchLogged { get; set; }

    /// <summary>Raised when the panel closes, whether or not a Catch was logged.</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    private readonly LogCatchModel _model = new();
    private List<SpeciesResponse>? _species;
    private bool _speciesFailed;
    private bool _isLogging;
    private string? _errorMessage;

    protected override async Task OnInitializedAsync() => await LoadSpeciesAsync();

    private async Task LoadSpeciesAsync()
    {
        _speciesFailed = false;
        try
        {
            _species = await CatchesApi.GetSpeciesAsync();
        }
        catch (Exception)
        {
            _speciesFailed = true;
        }
    }

    private async Task HandleSubmitAsync()
    {
        _isLogging = true;
        _errorMessage = null;

        try
        {
            // Denied, unsupported or slow location gives null, and the Catch is logged without one.
            var location = await Geolocation.GetCurrentLocationAsync();
            await CatchesApi.LogCatchAsync(new LogCatchRequest(
                TripId,
                _model.Species!,
                _model.LengthCm,
                _model.WeightKg,
                _model.SpotName,
                _model.Note,
                location is null ? null : new LocationRequest(location.Latitude, location.Longitude)));
        }
        // Catches explains a refusal (not the Angler's Trip, unknown, finished, invalid) in its problem details.
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden
                                          or HttpStatusCode.NotFound or HttpStatusCode.Conflict)
        {
            _errorMessage = (ex as ValidationApiException)?.Content?.Detail ?? RefusedFallbackMessage;
            return;
        }
        // Any other failure, not only network ones: an exception that escaped here would leave the panel stuck on
        // "Logging…" with nothing on screen.
        catch (Exception)
        {
            _errorMessage = FailedMessage;
            return;
        }
        finally
        {
            _isLogging = false;
        }

        await OnCatchLogged.InvokeAsync();
        await OnClose.InvokeAsync();
    }

    private async Task HandleCloseAsync() => await OnClose.InvokeAsync();
}
