using Kelp.Feed.Domain.FeedEntries;

namespace Kelp.Feed.Application.FeedEntries;

public class RecordCatchConditionsCommandHandler : ICommandHandler<RecordCatchConditionsCommand>
{
    private readonly IFeedEntryRepository _feedEntryRepository;

    public RecordCatchConditionsCommandHandler(IFeedEntryRepository feedEntryRepository)
    {
        _feedEntryRepository = feedEntryRepository;
    }

    public async Task HandleAsync(RecordCatchConditionsCommand command)
    {
        var entry = await _feedEntryRepository.GetCatchEntryAsync(FeedEntryKind.CatchLogged, command.CatchId)
            ?? throw new KeyNotFoundException($"The CatchLogged entry for Catch {command.CatchId} was not found.");

        entry.ApplyConditions(command.Conditions);
        await _feedEntryRepository.SaveChangesAsync();
    }
}
