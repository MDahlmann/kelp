using System.Net;
using Kelp.Client.Browser;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.AspNetCore.Components;
using Refit;

namespace Kelp.Client.Layout;

/// <summary>
/// The slide-up panel that starts a Trip: one optional Spot name, plus the browser's location when it gives one.
/// </summary>
public partial class StartTripPanel
{
    // Trips explains a 409 in its problem details, so this only shows if a response arrives without them.
    private const string AlreadyActiveFallbackMessage = "You already have an active Trip.";
    private const string FailedMessage = "Your Trip couldn't be started. Check your connection and try again.";

    [Inject] private ITripsApi TripsApi { get; set; } = null!;
    [Inject] private IBrowserGeolocation Geolocation { get; set; } = null!;

    /// <summary>Raised when the panel closes, whether or not a Trip was started.</summary>
    [Parameter] public EventCallback OnClose { get; set; }

    private readonly StartTripModel _model = new();
    private bool _isStarting;
    private string? _errorMessage;

    private async Task HandleSubmitAsync()
    {
        _isStarting = true;
        _errorMessage = null;

        try
        {
            // Denied, unsupported or slow location gives null, and the Trip starts without one.
            var location = await Geolocation.GetCurrentLocationAsync();
            await TripsApi.StartTripAsync(new StartTripRequest(_model.SpotName, location));
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            _errorMessage = (ex as ValidationApiException)?.Content?.Detail ?? AlreadyActiveFallbackMessage;
            return;
        }
        // Any other failure, not only network ones: an exception that escaped here would leave the panel stuck on
        // "Starting…" with nothing on screen.
        catch (Exception)
        {
            _errorMessage = FailedMessage;
            return;
        }
        finally
        {
            _isStarting = false;
        }

        await OnClose.InvokeAsync();
    }

    private async Task HandleCloseAsync() => await OnClose.InvokeAsync();
}
