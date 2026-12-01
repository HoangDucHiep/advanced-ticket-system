using Microsoft.AspNetCore.Http;

using Serilog.Context;

namespace TicketSystem.Shared.Infrastructure.Observability;

/// <summary>
/// Gives every request a correlation id: reuses a well-formed <c>X-Correlation-Id</c> from the client, otherwise
/// generates one. The id is echoed on the response and attached to every log line written during the request.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";

    private const int MaxLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault();
        if (!IsValid(correlationId))
        {
            // Never trim or repair a bad value: it is untrusted input and must not reach logs or headers.
            correlationId = Guid.NewGuid().ToString("N");
        }

        // OnStarting, not a direct assignment: UseExceptionHandler clears response headers before it writes a 500.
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

    /// <summary>1–64 characters, each an ASCII letter, digit, <c>.</c>, <c>_</c> or <c>-</c>.</summary>
    private static bool IsValid(string? value) =>
        value is { Length: > 0 and <= MaxLength } && value.All(IsAllowed);

    private static bool IsAllowed(char c) => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-';
}
