namespace BookStore.Application.Abstractions.Messaging;

/// <summary>A message sent through the mediator that produces <typeparamref name="TResponse"/>.</summary>
public interface IRequest<TResponse>;

/// <summary>A request that changes state. Handlers may write to the store.</summary>
public interface ICommand<TResponse> : IRequest<TResponse>;

/// <summary>A request that only reads. Handlers must not change state.</summary>
public interface IQuery<TResponse> : IRequest<TResponse>;
