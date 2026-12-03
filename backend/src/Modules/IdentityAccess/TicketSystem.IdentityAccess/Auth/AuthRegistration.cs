using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.IdentityAccess.Infrastructure.Lookups;
using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.IdentityAccess.Auth;

internal static class AuthRegistration
{
    /// <summary>Registers <see cref="ICurrentUser"/>, the role handler and one policy per role.</summary>
    public static IServiceCollection AddAuth(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IAuthorizationHandler, RoleAuthorizationHandler>();
        services.AddSingleton<IUserRoleProvider, DatabaseUserRoleProvider>();

        var authorization = services.AddAuthorizationBuilder();
        foreach (var role in Roles.All)
        {
            authorization.AddPolicy(role, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new RoleRequirement(role)));
        }

        authorization.AddPolicy(Roles.TheaterManagerOrAdministrator, policy => policy
            .RequireAuthenticatedUser()
            .AddRequirements(new RoleRequirement(Roles.TheaterManager, Roles.Administrator)));

        return services;
    }
}
