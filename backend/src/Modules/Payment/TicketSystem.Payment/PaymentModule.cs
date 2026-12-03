using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Contracts;
using TicketSystem.Payment.Infrastructure;
using TicketSystem.Payment.Infrastructure.Lookups;
using TicketSystem.Payment.Infrastructure.Sql;
using TicketSystem.Payment.Infrastructure.Stripe;
using TicketSystem.Shared.Infrastructure.Application;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.Payment;

/// <summary>
/// Extension methods for registering the Payment module services in the dependency injection container.
/// </summary>
public static class PaymentModule
{
    public static IServiceCollection AddPaymentModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<PaymentDbContext>(PaymentDbContext.SchemaName);
        services.AddModuleMigration<PaymentDbContext>(PaymentDbContext.SchemaName);
        services.AddApplicationHandlers(typeof(PaymentModule).Assembly);

        // Both keys are secrets and come from .env (Development) or the environment; a host without them does not start.
        services.AddOptions<StripeOptions>()
            .BindConfiguration(StripeOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IPaymentIntentSql, PaymentIntentSql>();
        services.AddScoped<IPaymentEventSql, PaymentEventSql>();

        // Singletons: they hold no request state, and the gateway keeps one Stripe client for the life of the process.
        services.AddSingleton<IPaymentGateway, StripePaymentGateway>();
        services.AddSingleton<IWebhookEventReader, StripeWebhookReader>();

        services.AddScoped<IPayments, Payments>();

        return services;
    }
}
