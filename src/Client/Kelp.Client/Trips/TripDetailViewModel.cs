using Kelp.Client.Anglers;
using Kelp.Client.Catches;
using Kelp.Client.Conditions;
using Kelp.Client.RefitInterfaces;

namespace Kelp.Client.Trips;

/// <summary>
/// One Catch as Trip Detail lists it. <see cref="Details"/> is its length and weight, if it has either, and
/// <see cref="Conditions"/> the weather where it was logged as text, or a dash when there are none.
/// </summary>
public record TripCatchViewModel(Guid Id, string Species, string? Details, string? SpotName, string? Note, DateTimeOffset LoggedAt, string Conditions);

/// <summary>
/// Trip Detail as the screen shows it. The selected Angler's own active Trip is the Active Trip screen
/// (<see cref="IsActiveTrip"/>); every other Trip, another Angler's above all, is only looked at.
/// <see cref="Conditions"/> are the weather where it started as text, or a dash when there are none.
/// </summary>
public record TripDetailViewModel(
    string Title,
    bool IsActiveTrip,
    string SpotName,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    string Conditions,
    bool CatchesUnavailable,
    IReadOnlyList<TripCatchViewModel> Catches)
{
    public static TripDetailViewModel From(TripDetailResponse detail, Guid? selectedAnglerId, AnglerDirectory anglers, SpeciesDirectory species)
    {
        var trip = detail.Trip;
        var isOwn = trip.AnglerId == selectedAnglerId;
        var isActiveTrip = isOwn && trip.FinishedAt is null;
        var title = isActiveTrip ? "Active Trip"
            : isOwn ? "Your Trip"
            : $"{anglers.GetDisplayName(trip.AnglerId)}'s Trip";

        var catches = detail.Catches
            .Select(c => new TripCatchViewModel(
                c.Id,
                species.GetDisplayName(c.Species),
                CatchMeasurements.Format(c.LengthCm, c.WeightKg),
                c.SpotName,
                c.Note,
                c.LoggedAt,
                ConditionsText.Format(c.Conditions)))
            .ToList();

        return new TripDetailViewModel(title, isActiveTrip, trip.SpotName ?? TripText.NoSpotName, trip.StartedAt, trip.FinishedAt,
            ConditionsText.Format(trip.Conditions), detail.CatchesUnavailable, catches);
    }
}
