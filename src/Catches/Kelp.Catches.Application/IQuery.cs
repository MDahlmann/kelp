namespace Kelp.Catches.Application;

/// <summary>A read that returns <typeparamref name="TResult"/>, a Contracts response type.</summary>
public interface IQuery<out TResult>;
