namespace Kelp.Catches.Application.Catches;

public class CaptureCatchConditionsCommandHandler : ICommandHandler<CaptureCatchConditionsCommand>
{
    private readonly ICatchRepository _catchRepository;
    private readonly IConditionsLookup _conditionsLookup;

    public CaptureCatchConditionsCommandHandler(ICatchRepository catchRepository, IConditionsLookup conditionsLookup)
    {
        _catchRepository = catchRepository;
        _conditionsLookup = conditionsLookup;
    }

    public async Task HandleAsync(CaptureCatchConditionsCommand command)
    {
        var loggedCatch = await _catchRepository.GetByIdAsync(command.CatchId)
            ?? throw new KeyNotFoundException($"Catch {command.CatchId} was not found.");

        // Without a place there is no weather to ask for, and a redelivered catch-logged finds them already captured.
        if (!loggedCatch.NeedsConditions) return;

        var conditions = await _conditionsLookup.LookupAsync(loggedCatch.Location, loggedCatch.LoggedAt);
        loggedCatch.RecordConditions(conditions);

        _catchRepository.AddToOutbox(new CatchConditionsCapturedEvent(loggedCatch.Id, conditions));
        await _catchRepository.SaveChangesAsync();
    }
}
