namespace Kelp.Trips.Application.Trips;

public class FinishTripCommandHandler : ICommandHandler<FinishTripCommand>
{
    private readonly ITripRepository _tripRepository;
    private readonly TimeProvider _timeProvider;

    public FinishTripCommandHandler(ITripRepository tripRepository, TimeProvider timeProvider)
    {
        _tripRepository = tripRepository;
        _timeProvider = timeProvider;
    }

    public async Task HandleAsync(FinishTripCommand command)
    {
        var trip = await _tripRepository.GetByIdAsync(command.TripId)
            ?? throw new KeyNotFoundException($"Trip {command.TripId} was not found.");

        if (trip.AnglerId != command.AnglerId)
            throw new ForbiddenException("You can only finish your own Trip.");

        var finishedAt = _timeProvider.GetUtcNowToTheMicrosecond();
        if (!trip.Finish(finishedAt))
            throw new ConflictException("This Trip has already been finished.");

        _tripRepository.AddToOutbox(new TripFinishedEvent(trip.Id, trip.AnglerId, trip.StartedAt, finishedAt, trip.CatchCount));
        await _tripRepository.SaveChangesAsync();
    }
}
