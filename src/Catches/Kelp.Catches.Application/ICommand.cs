namespace Kelp.Catches.Application;

/// <summary>A write that returns nothing.</summary>
public interface ICommand;

/// <summary>A write that returns <typeparamref name="TResponse"/>, such as the id of what it created.</summary>
public interface ICommand<out TResponse>;
