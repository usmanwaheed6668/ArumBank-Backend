using Serilog.Context;

namespace ArumBank.API.Middleware;

/// <summary>Reads or creates X-Correlation-ID, echoes it in the response and pushes it into every Serilog event.</summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderName].FirstOrDefault();
        // accept a client id only if it is short and harmless; otherwise generate our own
        var correlationId = !string.IsNullOrWhiteSpace(incoming) && incoming.Length <= 64
                            && incoming.All(c => char.IsLetterOrDigit(c) || c is '-' or '_')
            ? incoming
            : Guid.NewGuid().ToString("N");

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
}
