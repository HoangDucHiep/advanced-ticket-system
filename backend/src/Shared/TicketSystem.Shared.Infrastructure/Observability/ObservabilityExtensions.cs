using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Serilog;
using Serilog.Events;

namespace TicketSystem.Shared.Infrastructure.Observability;

public static class ObservabilityExtensions
{
    /// <summary>Tag on the health checks that decide readiness (Postgres, Redis).</summary>
    public const string ReadyTag = "ready";

    /// <summary>
    /// Registers Serilog as the logging provider: levels from configuration, extra sinks from DI, the log context,
    /// and JSON on the console. No global <c>Log.Logger</c>: every host owns its logger, so tests can run many hosts.
    /// </summary>
    public static IServiceCollection AddApiLogging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSerilog((serviceProvider, logger) => logger
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(serviceProvider)
            .Enrich.FromLogContext()
            .WriteTo.Console(LogFormatting.Json));

        return services;
    }

    /// <summary>
    /// Correlation id first, request logging second: the completion line is written inside the log context
    /// the correlation middleware opened, so it carries the id too.
    /// </summary>
    public static IApplicationBuilder UseApiObservability(this IApplicationBuilder app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseSerilogRequestLogging(options => options.GetLevel = GetRequestLevel);
        return app;
    }

    /// <summary><c>/health/live</c> runs no checks (is the process up); <c>/health/ready</c> runs the checks tagged <see cref="ReadyTag"/>.</summary>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) });
        return app;
    }

    /// <summary>Probes hit health endpoints every few seconds; keep them out of the log unless they fail with an exception.</summary>
    private static LogEventLevel GetRequestLevel(HttpContext context, double elapsedMs, Exception? exception)
    {
        if (exception is not null || context.Response.StatusCode >= 500)
        {
            return LogEventLevel.Error;
        }

        return context.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose : LogEventLevel.Information;
    }
}
