using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Payment.Domain.Intents;

/// <summary>Typed id of a <see cref="PaymentIntent"/>; it is also <c>metadata.intent_id</c> and the idempotency key at Stripe.</summary>
internal readonly record struct PaymentIntentId(Guid Value) : IEntityId<PaymentIntentId>
{
    /// <inheritdoc />
    public static PaymentIntentId From(Guid value) => new(value);
}
