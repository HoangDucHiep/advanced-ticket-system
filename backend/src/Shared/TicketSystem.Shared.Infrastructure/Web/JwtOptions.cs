using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Shared.Infrastructure.Web;

/// <summary>
/// Settings for validating access tokens. The signing key comes from the .env of the repository (Development) or an environment
/// variable, never from appsettings.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Gets the HMAC key; 32 characters (256 bits) is the minimum for HS256.</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;
}
