using BookStore.Application;
using BookStore.Application.Abstractions.Messaging;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BookStore.Application.Tests.Messaging;

public sealed class SenderTests
{
    [Fact]
    public async Task Send_routes_request_to_its_handler()
    {
        await using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.Send(new Ping("hello"));

        Assert.Equal("pong: hello", result);
    }

    [Fact]
    public async Task Send_runs_pipeline_behaviors_in_registration_order_around_the_handler()
    {
        var calls = new List<string>();
        await using var provider = BuildProvider(services =>
        {
            services.AddSingleton(calls);
            services.AddScoped<IPipelineBehavior<Ping, string>, RecordingBehavior>();
        });
        var sender = provider.GetRequiredService<ISender>();

        await sender.Send(new Ping("x"));

        Assert.Equal(["before", "handler", "after"], calls);
    }

    [Fact]
    public async Task Send_throws_ValidationException_and_skips_handler_when_request_is_invalid()
    {
        var calls = new List<string>();
        await using var provider = BuildProvider(services =>
        {
            services.AddSingleton(calls);
            services.AddScoped<IValidator<Ping>, PingValidator>();
        });
        var sender = provider.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<ValidationException>(() => sender.Send(new Ping("")));
        Assert.DoesNotContain("handler", calls);
    }

    private static ServiceProvider BuildProvider(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMediator(typeof(SenderTests).Assembly);
        services.AddSingleton<List<string>>();
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    public sealed record Ping(string Message) : IQuery<string>;

    public sealed class PingHandler(List<string> calls) : IRequestHandler<Ping, string>
    {
        public Task<string> Handle(Ping request, CancellationToken cancellationToken)
        {
            calls.Add("handler");
            return Task.FromResult($"pong: {request.Message}");
        }
    }

    public sealed class PingValidator : AbstractValidator<Ping>
    {
        public PingValidator() => RuleFor(p => p.Message).NotEmpty();
    }

    public sealed class RecordingBehavior(List<string> calls) : IPipelineBehavior<Ping, string>
    {
        public async Task<string> Handle(Ping request, RequestHandlerDelegate<string> next, CancellationToken cancellationToken)
        {
            calls.Add("before");
            var response = await next(cancellationToken);
            calls.Add("after");
            return response;
        }
    }
}
