using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Stripe;

using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Domain.Intents;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Infrastructure.Stripe;

/// <summary>
/// Stripe implementation of <see cref="IPaymentGateway"/> (R5). Called outside any transaction. The intent id is the
/// <c>Idempotency-Key</c>, so a retry after a timeout returns the same PaymentIntent instead of making a second one, and
/// it is also <c>metadata.intent_id</c>, which is how the webhook finds the intent again.
/// </summary>
internal sealed class StripePaymentGateway(IOptions<StripeOptions> options, ILogger<StripePaymentGateway> logger)
    : IPaymentGateway
{
    // One client per gateway (a singleton): it carries the API key and reuses one HTTP connection pool.
    private readonly PaymentIntentService _service = new(new StripeClient(options.Value.SecretKey));

    /// <inheritdoc />
    public async Task<Result<ProviderPayment>> CreateIntentAsync(
        Guid intentId, long amount, string currency, CancellationToken ct)
    {
        var create = new PaymentIntentCreateOptions
        {
            // VND is a zero-decimal currency for Stripe: the amount is in dong, not multiplied by 100.
            Amount = amount,
            Currency = currency.ToLowerInvariant(),
            Metadata = new Dictionary<string, string> { [StripeFields.IntentIdMetadata] = intentId.ToString() },

            // Card only, no redirect: the client confirms the payment on the page, so no return URL is needed.
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions
            {
                Enabled = true,
                AllowRedirects = "never",
            },
        };

        try
        {
            var intent = await _service.CreateAsync(
                create, new RequestOptions { IdempotencyKey = intentId.ToString() }, ct);
            return new ProviderPayment(intent.Id, intent.ClientSecret);
        }
        catch (Exception exception) when (exception is StripeException or HttpRequestException
                                              || (exception is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning(
                exception, "Stripe did not create the payment for intent {IntentId}: {StripeCode}", intentId, (exception as StripeException)?.StripeError?.Code);
            return PaymentErrors.ProviderUnavailable;
        }
    }
}
