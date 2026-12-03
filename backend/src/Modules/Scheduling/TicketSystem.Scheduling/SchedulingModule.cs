using System;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Scheduling.Application.Abstractions;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Scheduling.Infrastructure;
using TicketSystem.Scheduling.Infrastructure.Lookups;
using TicketSystem.Scheduling.Infrastructure.Repositories;
using TicketSystem.Shared.Infrastructure.Application;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Scheduling;


/// <summary>
/// Extension methods for registering the Scheduling module services in the dependency injection container.
/// </summary>
public static class SchedulingModule
{
    public static IServiceCollection AddSchedulingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<SchedulingDbContext>(SchedulingDbContext.SchemaName);
        services.AddModuleMigration<SchedulingDbContext>(SchedulingDbContext.SchemaName);
        services.AddApplicationHandlers(typeof(SchedulingModule).Assembly);

        services.AddScoped<IMovieRepository, MovieRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<IShowtimeRepository, ShowtimeRepository>();

        services.AddScoped<IShowtimeLookup, ShowtimeLookup>();

        services.AddSingleton<IModuleSeeder, SchedulingSeeder>();

        return services;
    }
}
