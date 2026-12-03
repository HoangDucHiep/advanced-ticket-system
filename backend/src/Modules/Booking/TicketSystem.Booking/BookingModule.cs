using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Booking.Application.Abstractions;
using TicketSystem.Booking.Application.Holds;
using TicketSystem.Booking.Infrastructure;
using TicketSystem.Booking.Infrastructure.Repositories;
using TicketSystem.Booking.Infrastructure.Sql;
using TicketSystem.Shared.Infrastructure.Application;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Booking;

/// <summary>
/// Extension methods for registering the Booking module services in the dependency injection container.
/// </summary>
public static class BookingModule
{
    public static IServiceCollection AddBookingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<BookingDbContext>(BookingDbContext.SchemaName);
        services.AddModuleMigration<BookingDbContext>(BookingDbContext.SchemaName);
        services.AddApplicationHandlers(typeof(BookingModule).Assembly);

        services.AddOptions<HoldOptions>()
            .BindConfiguration(HoldOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IDatabaseClock, DatabaseClock>();
        services.AddScoped<IBookingPaymentSql, BookingPaymentSql>();

        return services;
    }
}
