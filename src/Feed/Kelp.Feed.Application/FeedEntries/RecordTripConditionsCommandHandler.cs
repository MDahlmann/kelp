using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

public class RecordTripConditionsCommandHandler : ICommandHandler<RecordTripConditionsCommand>
{
    private readonly IFeedEntryRepository _feedEntryRepository;

    public RecordTripConditionsCommandHandler(IFeedEntryRepository feedEntryRepository)
    {
        _feedEntryRepository = feedEntryRepository;
    }

    public async Task HandleAsync(RecordTripConditionsCommand command)
    {
        var entry = await _feedEntryRepository.GetTripEntryAsync(FeedEntryKind.TripStarted, command.TripId)
            ?? throw new KeyNotFoundException($"The TripStarted entry for Trip {command.TripId} was not found.");

        entry.ApplyConditions(command.Conditions);
        await _feedEntryRepository.SaveChangesAsync();
    }
}
