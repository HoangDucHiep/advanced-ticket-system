using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.IdentityAccess.Application.Abstractions;
using TicketSystem.IdentityAccess.Auth;
using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.IdentityAccess.Infrastructure;
using TicketSystem.IdentityAccess.Infrastructure.Lookups;
using TicketSystem.IdentityAccess.Infrastructure.Repositories;
using TicketSystem.IdentityAccess.Infrastructure.Security;
using TicketSystem.Shared.Infrastructure.Application;
using TicketSystem.Shared.Infrastructure.Persistence;

namespace TicketSystem.IdentityAccess;

/// <summary>
/// Extension methods for registering the IdentityAccess module services in the dependency injection container.
/// </summary>
public static class IdentityAccessModule
{
    public static IServiceCollection AddIdentityAccessModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuth();

        services.AddModuleDbContext<IdentityDbContext>(IdentityDbContext.SchemaName);
        services.AddModuleMigration<IdentityDbContext>(IdentityDbContext.SchemaName);
        services.AddApplicationHandlers(typeof(IdentityAccessModule).Assembly);

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<ICredentialHasher, Pbkdf2CredentialHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        services.AddSingleton<IUserLookup, DatabaseUserLookup>();

        // Validated when the seed command reads it, not at startup: the API itself needs no seed password.
        services.AddOptions<SeedOptions>().BindConfiguration(SeedOptions.SectionName).ValidateDataAnnotations();
        services.AddSingleton<IModuleSeeder, IdentitySeeder>();

        return services;
    }
}
