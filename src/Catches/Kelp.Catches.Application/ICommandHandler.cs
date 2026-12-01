namespace Kelp.Catches.Application;

/// <summary>Carries out one kind of command that returns nothing.</summary>
public interface ICommandHandler<in TCommand> where TCommand : ICommand
{
    Task HandleAsync(TCommand command);
}

/// <summary>Carries out one kind of command and returns its result.</summary>
public interface ICommandHandler<in TCommand, TResponse> where TCommand : ICommand<TResponse>
{
    Task<TResponse> HandleAsync(TCommand command);
}
