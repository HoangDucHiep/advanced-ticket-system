using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Domain.Intents;

/// <summary>Error codes of the payment use cases (api-contract, "Payment").</summary>
internal static class PaymentErrors
{
    /// <summary>The payment provider failed or did not answer; asking again is safe (the idempotency key is the intent id).</summary>
    public static Error ProviderUnavailable { get; } = new()
    {
        Code = "PAYMENT_PROVIDER_UNAVAILABLE",
        Title = "The payment provider is not available",
        Action = "Try again in a moment.",
        Type = ErrorType.ProviderUnavailable,
    };

    /// <summary>The signature of a webhook is missing or wrong, or its body is not an event (concurrency.md #7, step 1).</summary>
    public static Error InvalidWebhookSignature { get; } = new()
    {
        Code = "INVALID_WEBHOOK_SIGNATURE",
        Title = "The webhook signature is not valid",
        Action = "Send the event as the payment provider signed it.",
        Type = ErrorType.Validation,
    };

    /// <summary>No intent has this id. Only reachable through a bug of the caller.</summary>
    public static Error IntentNotFound { get; } = new()
    {
        Code = "PAYMENT_INTENT_NOT_FOUND",
        Title = "The payment intent does not exist",
        Action = "Ask for the payment of an existing booking.",
        Type = ErrorType.NotFound,
    };
}
