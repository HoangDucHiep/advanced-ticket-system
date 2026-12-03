namespace TicketSystem.Payment.Infrastructure.Stripe;

/// <summary>Names of Stripe fields that both the gateway and the webhook reader rely on.</summary>
internal static class StripeFields
{
    /// <summary>Metadata key that carries our intent id on the PaymentIntent and on every event about it.</summary>
    public const string IntentIdMetadata = "intent_id";
}
