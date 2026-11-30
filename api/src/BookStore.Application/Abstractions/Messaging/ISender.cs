namespace BookStore.Application.Abstractions.Messaging;

/// <summary>Entry point of the mediator: sends a request to its single handler.</summary>
public interface ISender
{
    Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}
