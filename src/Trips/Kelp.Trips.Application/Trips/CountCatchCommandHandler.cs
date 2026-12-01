namespace Kelp.Trips.Application.Trips;

public class CountCatchCommandHandler : ICommandHandler<CountCatchCommand>
{
    private readonly ITripRepository _tripRepository;

    public CountCatchCommandHandler(ITripRepository tripRepository)
    {
        _tripRepository = tripRepository;
    }

    public async Task HandleAsync(CountCatchCommand command)
    {
        var trip = await _tripRepository.GetByIdAsync(command.TripId)
            ?? throw new KeyNotFoundException($"Trip {command.TripId} was not found.");

        if (!trip.CountCatch(command.CatchId)) return;

        await _tripRepository.SaveChangesAsync();
    }
}
