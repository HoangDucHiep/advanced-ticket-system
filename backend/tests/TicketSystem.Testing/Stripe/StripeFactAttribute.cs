namespace TicketSystem.Testing.Stripe;

/// <summary>
/// A <see cref="FactAttribute"/> for tests that call the real Stripe test mode. It is skipped, with a message that says
/// why, when the machine has no Stripe test key (<see cref="StripeTestKey"/>), so a machine or CI job without the key stays green.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class StripeFactAttribute : FactAttribute
{
    /// <summary>Initializes the attribute and sets <see cref="FactAttribute.Skip"/> when the key is missing.</summary>
    public StripeFactAttribute()
    {
        if (Key is null)
        {
            Skip = $"Needs a Stripe test-mode secret key: set {StripeTestKey.Name}=sk_test_... in the .env at the root of the repository (or as an environment variable).";
        }
    }

    /// <summary>Gets the Stripe test secret key, or <c>null</c> when the machine has none.</summary>
    public static string? Key => StripeTestKey.Value;
}
