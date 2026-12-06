using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.Anglers;

/// <summary>
/// One other Angler as the Anglers tab lists them. <see cref="Href"/> opens their Trips, and <see cref="IsOnATrip"/> is
/// the "on a Trip" marker.
/// </summary>
public record AnglerListItemViewModel(Guid AnglerId, string Name, string Href, bool IsOnATrip)
{
    /// <summary>Every Angler in <paramref name="anglers"/> except the selected one, in the directory's order.</summary>
    public static List<AnglerListItemViewModel> ListOthers(AnglerDirectory anglers, Guid? selectedAnglerId, IReadOnlyList<ActiveTripResponse> activeTrips)
    {
        var onATrip = activeTrips.Select(t => t.AnglerId).ToHashSet();

        return anglers.All
            .Where(a => a.Id != selectedAnglerId)
            .Select(a => new AnglerListItemViewModel(a.Id, a.Name, $"anglers/{a.Id}", onATrip.Contains(a.Id)))
            .ToList();
    }
}
