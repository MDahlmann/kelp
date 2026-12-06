namespace Kelp.Trips.Application.Trips;

public class CaptureTripConditionsCommandHandler : ICommandHandler<CaptureTripConditionsCommand>
{
    private readonly ITripRepository _tripRepository;
    private readonly IConditionsLookup _conditionsLookup;

    public CaptureTripConditionsCommandHandler(ITripRepository tripRepository, IConditionsLookup conditionsLookup)
    {
        _tripRepository = tripRepository;
        _conditionsLookup = conditionsLookup;
    }

    public async Task HandleAsync(CaptureTripConditionsCommand command)
    {
        var trip = await _tripRepository.GetByIdAsync(command.TripId)
            ?? throw new KeyNotFoundException($"Trip {command.TripId} was not found.");

        // Without a place there is no weather to ask for, and a redelivered trip-started finds them already captured.
        if (!trip.NeedsConditions) return;

        var conditions = await _conditionsLookup.LookupAsync(trip.StartLocation, trip.StartedAt);
        trip.RecordConditions(conditions);

        _tripRepository.AddToOutbox(new TripConditionsCapturedEvent(trip.Id, conditions));
        await _tripRepository.SaveChangesAsync();
    }
}
