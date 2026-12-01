using Kelp.Catches.Domain.KnownTrips;

namespace Kelp.Catches.Application.KnownTrips;

public class RecordTripStartedCommandHandler : ICommandHandler<RecordTripStartedCommand>
{
    private readonly IKnownTripRepository _knownTripRepository;

    public RecordTripStartedCommandHandler(IKnownTripRepository knownTripRepository)
    {
        _knownTripRepository = knownTripRepository;
    }

    public async Task HandleAsync(RecordTripStartedCommand command)
    {
        if (await _knownTripRepository.GetKnownTripAsync(command.TripId) != null) return;

        await _knownTripRepository.AddKnownTripAsync(KnownTrip.Started(command.TripId, command.AnglerId));
        await _knownTripRepository.SaveChangesAsync();
    }
}
