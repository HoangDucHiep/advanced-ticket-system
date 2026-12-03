using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Shared.Infrastructure.Application;
using TicketSystem.Shared.Infrastructure.Persistence;
using TicketSystem.Ticketing.Application.Abstractions;
using TicketSystem.Ticketing.Infrastructure;
using TicketSystem.Ticketing.Infrastructure.Repositories;

namespace TicketSystem.Ticketing;

/// <summary>
/// Extension methods for registering the Ticketing module services in the dependency injection container.
/// </summary>
public static class TicketingModule
{
    public static IServiceCollection AddTicketingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<TicketingDbContext>(TicketingDbContext.SchemaName);
        services.AddModuleMigration<TicketingDbContext>(TicketingDbContext.SchemaName);
        services.AddApplicationHandlers(typeof(TicketingModule).Assembly);

        services.AddScoped<ITicketRepository, TicketRepository>();

        return services;
    }
}
