using System.Text.RegularExpressions;
using Serilog.Context;

namespace BookStore.Api.Infrastructure;

/// <summary>
/// Gives every request a correlation ID (reusing a well-formed incoming
/// X-Correlation-ID header), echoes it on the response, and pushes it into the
/// Serilog log context. Every log line written while handling the request,
/// including the outbound Open Library call, carries the same CorrelationId.
/// </summary>
internal sealed partial class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderName].ToString();
        var correlationId = SafeId().IsMatch(incoming) ? incoming : Guid.NewGuid().ToString("N");

        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }

    // Do not trust arbitrary header content into logs.
    [GeneratedRegex("^[A-Za-z0-9-]{8,64}$")]
    private static partial Regex SafeId();
}
