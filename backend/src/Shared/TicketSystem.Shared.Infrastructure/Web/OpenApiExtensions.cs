using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Scalar.AspNetCore;

namespace TicketSystem.Shared.Infrastructure.Web;

public static class OpenApiExtensions
{
    public static IServiceCollection AddApiDocs(this IServiceCollection services) => services.AddOpenApi();

    public static WebApplication MapApiDocs(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return app;
        }

        app.MapOpenApi();
        app.MapScalarApiReference();
        return app;
    }
}
