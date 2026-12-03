using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Application.Abstractions;

/// <summary>
/// Port to the payment provider (R5): the only place where money is asked for. Implemented in <c>Infrastructure/Stripe</c>;
/// no provider type crosses this interface.
/// </summary>
internal interface IPaymentGateway
{
    /// <summary>
    /// Creates the payment at the provider for <paramref name="amount"/> (in the smallest unit of the currency; VND has
    /// none). <paramref name="intentId"/> is both the idempotency key and the metadata that links the provider's
    /// notifications back to the intent, so calling twice with the same id returns the same payment. Fails with
    /// <c>PAYMENT_PROVIDER_UNAVAILABLE</c> when the provider fails or does not answer.
    /// </summary>
    Task<Result<ProviderPayment>> CreateIntentAsync(Guid intentId, long amount, string currency, CancellationToken ct);
}

/// <summary>A payment as the provider created it.</summary>
/// <param name="ProviderIntentId">Id at the provider (<c>pi_...</c>).</param>
/// <param name="ClientSecret">What the client gives the provider's script to pay.</param>
internal sealed record ProviderPayment(string ProviderIntentId, string ClientSecret);
