using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Domain.Intents;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Tests;

/// <summary>
/// The payment provider of the tests that do not need the network: answers <c>pi_fake_&lt;n&gt;</c> and
/// <c>pi_fake_&lt;n&gt;_secret_fake_&lt;n&gt;</c>, counts the calls, and can be told to fail. Registered over the real
/// Stripe gateway with <c>ApiFactory.WithServices</c>; the real webhook verifier stays in place.
/// </summary>
internal sealed class FakePaymentGateway : IPaymentGateway
{
    private int _calls;

    /// <summary>Gets how many times the provider was asked to create a payment.</summary>
    public int CreateCalls => Volatile.Read(ref _calls);

    /// <summary>Gets or sets whether the next calls fail with <c>PAYMENT_PROVIDER_UNAVAILABLE</c>.</summary>
    public bool Fail { get; set; }

    public Task<Result<ProviderPayment>> CreateIntentAsync(Guid intentId, long amount, string currency, CancellationToken ct)
    {
        var n = Interlocked.Increment(ref _calls);
        return Task.FromResult(Fail
            ? Result<ProviderPayment>.Failure(PaymentErrors.ProviderUnavailable)
            : Result<ProviderPayment>.Success(new ProviderPayment($"pi_fake_{n}", $"pi_fake_{n}_secret_fake_{n}")));
    }
}
