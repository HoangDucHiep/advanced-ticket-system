using System.Security.Cryptography;
using System.Text;

namespace TicketSystem.Testing.Stripe;

/// <summary>
/// Builds the <c>Stripe-Signature</c> header the way Stripe does: <c>t=&lt;unix&gt;,v1=&lt;hex HMAC-SHA256(secret, "&lt;t&gt;.&lt;body&gt;")&gt;</c>.
/// Tests sign with <see cref="ApiFactory.StripeWebhookSecret"/>, the secret every test host is configured with.
/// </summary>
public static class StripeTestSigner
{
    /// <summary>Signs <paramref name="body"/> at <paramref name="timestamp"/> (default: now) with <paramref name="secret"/> (default: the test secret).</summary>
    public static string Sign(string body, DateTimeOffset? timestamp = null, string secret = ApiFactory.StripeWebhookSecret)
    {
        var seconds = (timestamp ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{seconds}.{body}"));
        return $"t={seconds},v1={Convert.ToHexStringLower(hash)}";
    }
}
