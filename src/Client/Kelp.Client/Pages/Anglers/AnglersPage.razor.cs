using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.AspNetCore.Components;

namespace Kelp.Client.Pages.Anglers;

/// <summary>
/// Every other Angler from <c>anglers.json</c>, each marked if they are on a Trip right now. The markers load when the
/// tab is opened, not live. Tapping an Angler opens their Trips.
/// </summary>
public partial class AnglersPage
{
    private const string LoadFailedMessage = "Couldn't see who's on a Trip. Check your connection and try again.";

    [Inject] private ITripsApi TripsApi { get; set; } = null!;
    [Inject] private AnglerDirectory Anglers { get; set; } = null!;
    [Inject] private SelectedAnglerState SelectedAngler { get; set; } = null!;

    private List<ActiveTripResponse> _activeTrips = [];
    private string? _errorMessage;

    // The Anglers come from the client's own list, so they show at once, and without the markers if Trips can't answer.
    private List<AnglerListItemViewModel> Others
        => AnglerListItemViewModel.ListOthers(Anglers, SelectedAngler.Angler?.Id, _activeTrips);

    protected override async Task OnInitializedAsync() => await LoadAsync();

    // Any failure shows the notice with Try again, rather than escaping and breaking the page.
    private async Task LoadAsync()
    {
        _errorMessage = null;

        try
        {
            _activeTrips = await TripsApi.GetActiveTripsAsync();
        }
        catch (Exception)
        {
            _errorMessage = LoadFailedMessage;
        }
    }

    private async Task HandleRetryAsync() => await LoadAsync();
}
