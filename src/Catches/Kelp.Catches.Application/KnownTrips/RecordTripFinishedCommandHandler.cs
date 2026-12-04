using Kelp.Catches.Domain.KnownTrips;

namespace Kelp.Catches.Application.KnownTrips;

public class RecordTripFinishedCommandHandler : ICommandHandler<RecordTripFinishedCommand>
{
    private readonly IKnownTripRepository _knownTripRepository;

    public RecordTripFinishedCommandHandler(IKnownTripRepository knownTripRepository)
    {
        _knownTripRepository = knownTripRepository;
    }

    public async Task HandleAsync(RecordTripFinishedCommand command)
    {
        var knownTrip = await _knownTripRepository.GetKnownTripAsync(command.TripId);
        if (knownTrip == null)
        {
            await _knownTripRepository.AddKnownTripAsync(KnownTrip.Finished(command.TripId, command.AnglerId));
            await _knownTripRepository.SaveChangesAsync();

            // A trip-started that raced past the check above keeps its active copy instead of this one, so read back
            // what was stored and finish that.
            knownTrip = await _knownTripRepository.GetKnownTripAsync(command.TripId);
        }

        if (knownTrip is not { IsActive: true }) return;

        knownTrip.Finish();
        await _knownTripRepository.SaveChangesAsync();
    }
}
