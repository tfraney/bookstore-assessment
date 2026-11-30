using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace BookStore.Application.Abstractions.Messaging;

/// <summary>
/// A small hand-rolled mediator. It resolves the handler for a request from DI
/// and runs it inside the registered pipeline behaviors.
/// </summary>
/// <remarks>
/// <see cref="Send{TResponse}"/> only knows the response type at compile time, so a
/// strongly typed <see cref="Dispatcher{TRequest,TResponse}"/> is built once per
/// request type (via reflection) and cached. Every call after that is plain
/// generic code with no reflection.
/// </remarks>
internal sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    private static readonly ConcurrentDictionary<Type, object> Dispatchers = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var dispatcher = (Dispatcher<TResponse>)Dispatchers.GetOrAdd(
            request.GetType(),
            requestType => Activator.CreateInstance(
                typeof(Dispatcher<,>).MakeGenericType(requestType, typeof(TResponse)))!);

        return dispatcher.Dispatch(request, serviceProvider, cancellationToken);
    }

    private abstract class Dispatcher<TResponse>
    {
        public abstract Task<TResponse> Dispatch(
            IRequest<TResponse> request,
            IServiceProvider services,
            CancellationToken cancellationToken);
    }

    private sealed class Dispatcher<TRequest, TResponse> : Dispatcher<TResponse>
        where TRequest : IRequest<TResponse>
    {
        public override Task<TResponse> Dispatch(
            IRequest<TResponse> request,
            IServiceProvider services,
            CancellationToken cancellationToken)
        {
            var typedRequest = (TRequest)request;
            var handler = services.GetRequiredService<IRequestHandler<TRequest, TResponse>>();

            RequestHandlerDelegate<TResponse> pipeline = ct => handler.Handle(typedRequest, ct);

            // Wrap from the inside out so the first registered behavior runs first.
            foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResponse>>().Reverse())
            {
                var next = pipeline;
                pipeline = ct => behavior.Handle(typedRequest, next, ct);
            }

            return pipeline(cancellationToken);
        }
    }
}
