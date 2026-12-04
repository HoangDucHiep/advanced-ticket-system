using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Scalar.AspNetCore;

namespace TicketSystem.Shared.Infrastructure.Web;

/// <summary>
/// The OpenAPI document (<c>/openapi/v1.json</c>) and its Scalar UI (<c>/scalar/v1</c>), B15. Always on in Development;
/// anywhere else only when <see cref="PublicSettingKey"/> is <c>true</c>, which the production compose file sets so
/// that anyone can read the contract of the public demo. Off by default: publishing the docs is a decision, not an accident.
/// </summary>
public static class OpenApiExtensions
{
    /// <summary>Setting that publishes the docs outside Development (environment variable <c>ApiDocs__Public</c>).</summary>
    public const string PublicSettingKey = "ApiDocs:Public";

    public static IServiceCollection AddApiDocs(this IServiceCollection services) => services.AddOpenApi();

    public static WebApplication MapApiDocs(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !app.Configuration.GetValue<bool>(PublicSettingKey))
        {
            return app;
        }

        app.MapOpenApi();
        app.MapScalarApiReference();
        return app;
    }
}
