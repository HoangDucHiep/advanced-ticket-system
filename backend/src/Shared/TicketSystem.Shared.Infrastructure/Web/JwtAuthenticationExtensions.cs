using System.Text;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace TicketSystem.Shared.Infrastructure.Web;

public static class JwtAuthenticationExtensions
{
    /// <summary>
    /// Adds JWT bearer authentication. Invalid <see cref="JwtOptions"/> stop the host at startup. No fallback
    /// policy is set: endpoints without <c>[Authorize]</c> stay public.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Configured through IOptions so the validated JwtOptions are used, not a second read of configuration.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                var options = jwt.Value;

                // Keep claim names as issued: "sub" stays "sub", and a "role" claim is never mapped to a
                // role that IsInRole would trust.
                bearer.MapInboundClaims = false;

                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Issuer,
                    ValidateAudience = true,
                    ValidAudience = options.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.Zero, // the default allows 5 minutes of grace after expiry
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256], // pinned: no algorithm switching
                };
            });

        return services;
    }
}
