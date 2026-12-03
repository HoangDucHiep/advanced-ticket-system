using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Application.Intents;
using TicketSystem.Payment.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Infrastructure.Lookups;

/// <summary>
/// The contract <see cref="IPayments"/> (R4). The methods that run "in the caller's unit of work" use the connection and
/// transaction the caller already began, through the SQL port. <see cref="ConnectProviderAsync"/> does not: it calls the
/// payment provider, which never happens inside a transaction (ADR-0006), so it reads and writes in units of work of
/// its own, each in a DI scope of its own (a unit of work begins only once per scope).
/// </summary>
internal sealed class Payments(
    IPaymentIntentSql intents,
    IPaymentGateway gateway,
    IServiceScopeFactory scopes) : IPayments
{
    /// <inheritdoc />
    public Task<PaymentIntentDto> EnsureIntentAsync(Guid bookingId, long amount, CancellationToken ct) =>
        intents.EnsureAsync(bookingId, amount, ct);

    /// <inheritdoc />
    public async Task<Result<PaymentIntentDto>> ConnectProviderAsync(Guid intentId, CancellationToken ct)
    {
        var current = await ReadInOwnScopeAsync(intentId, ct);
        if (current.IsFailure || current.Value.ClientSecret is not null)
        {
            // Already connected: no second call to the provider.
            return current;
        }

        var intent = current.Value;
        var created = await gateway.CreateIntentAsync(intent.IntentId, intent.Amount, intent.Currency, ct);
        if (created.IsFailure)
        {
            return created.Error;
        }

        return await SaveInOwnScopeAsync(intentId, created.Value, ct);
    }

    /// <inheritdoc />
    public Task<bool> CaptureAsync(Guid intentId, CancellationToken ct) => intents.CaptureAsync(intentId, ct);

    /// <inheritdoc />
    public async Task<PaymentStatusDto?> FindByBookingAsync(Guid bookingId, CancellationToken ct)
    {
        var intent = await intents.FindByBookingAsync(bookingId, ct);

        // No refund exists before M2-07, so there is nothing to report in RefundStatus.
        return intent is null ? null : new PaymentStatusDto(intent.Status, null);
    }

    private async Task<Result<PaymentIntentDto>> ReadInOwnScopeAsync(Guid intentId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IQueryHandler<GetIntentQuery, PaymentIntentDto>>();
        return await handler.HandleAsync(new GetIntentQuery(intentId), ct);
    }

    private async Task<Result<PaymentIntentDto>> SaveInOwnScopeAsync(
        Guid intentId, ProviderPayment payment, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var handler = scope.ServiceProvider
            .GetRequiredService<ICommandHandler<SaveProviderIntentCommand, PaymentIntentDto>>();
        return await handler.HandleAsync(
            new SaveProviderIntentCommand(intentId, payment.ProviderIntentId, payment.ClientSecret), ct);
    }
}
