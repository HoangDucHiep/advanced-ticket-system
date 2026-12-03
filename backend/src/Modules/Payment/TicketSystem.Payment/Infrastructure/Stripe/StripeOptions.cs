using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Payment.Infrastructure.Stripe;

/// <summary>
/// Stripe settings (B11), bound from <c>Stripe</c>. Both values are secrets: they come from the .env of the repository (Development, B11) or the
/// environment, never from a file in the repository. Validated at startup, so a host without them does not start.
/// </summary>
internal sealed class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>Gets the secret API key (<c>sk_...</c>), used to create payments.</summary>
    [Required]
    public string SecretKey { get; init; } = string.Empty;

    /// <summary>Gets the signing secret of the webhook endpoint (<c>whsec_...</c>), used to check notifications.</summary>
    [Required]
    public string WebhookSecret { get; init; } = string.Empty;
}
