using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.IdentityAccess.Auth;

namespace TicketSystem.IdentityAccess;

/// <summary>
/// Extension methods for registering the IdentityAccess module services in the dependency injection container.
/// </summary>
public static class IdentityAccessModule
{
    public static IServiceCollection AddIdentityAccessModule(this IServiceCollection services, IConfiguration configuration)
    {
        // Register the authentication and authorization services
        services.AddAuth();

        return services;
    }
}
