using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.Trips;

/// <summary>
/// One Trip as My Trips and an Angler's Trips list it. Every Trip opens Trip Detail at <see cref="Href"/>, which shows
/// the selected Angler's own active Trip as the Active Trip screen. <see cref="Status"/> says whether it is still going
/// or how long it lasted.
/// </summary>
public record TripListItemViewModel(Guid TripId, string Href, string SpotName, DateTimeOffset StartedAt, string Status, string CatchCount)
{
    public static TripListItemViewModel From(TripResponse trip, Guid? selectedAnglerId)
    {
        var status = trip.FinishedAt is { } finishedAt ? TripText.Duration(finishedAt - trip.StartedAt)
            : trip.AnglerId == selectedAnglerId ? "Active Trip"
            : "Still fishing";

        return new TripListItemViewModel(trip.Id, $"trips/{trip.Id}", trip.SpotName ?? TripDetailViewModel.NoSpotName,
            trip.StartedAt, status, TripText.CatchCount(trip.CatchCount));
    }
}
