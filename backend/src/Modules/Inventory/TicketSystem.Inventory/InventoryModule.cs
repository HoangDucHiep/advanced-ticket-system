using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Inventory.Application.Abstractions;
using TicketSystem.Inventory.Contracts;
using TicketSystem.Inventory.Infrastructure;
using TicketSystem.Inventory.Infrastructure.Lookups;
using TicketSystem.Inventory.Infrastructure.Sql;
using TicketSystem.Shared.Infrastructure.Application;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Inventory;

/// <summary>
/// Extension methods for registering the Inventory module services in the dependency injection container.
/// </summary>
public static class InventoryModule
{
    public static IServiceCollection AddInventoryModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<InventoryDbContext>(InventoryDbContext.SchemaName);
        services.AddModuleMigration<InventoryDbContext>(InventoryDbContext.SchemaName);
        services.AddApplicationHandlers(typeof(InventoryModule).Assembly);

        services.AddScoped<IShowtimeSeatSql, ShowtimeSeatSql>();
        services.AddScoped<ISeatBlockSql, SeatBlockSql>();

        services.AddScoped<ISeatInventory, SeatInventory>();

        return services;
    }
}
