using Microsoft.Extensions.Logging;

using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Contracts;
using TicketSystem.Payment.Domain.Intents;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Application.Webhooks;

/// <summary>
/// Receives a notification of the payment provider (concurrency.md #7, "Nhận"). One transaction: the event row is
/// written first, so a repeated event id stops here; a payment that succeeded is announced in-process to Booking, whose
/// handler (and Ticketing behind it) runs in this same transaction. Any exception rolls back everything including the
/// event row, so the provider's retry finds a clean slate (ADR-0009).
/// </summary>
internal sealed class HandleStripeWebhookHandler(
    IWebhookEventReader reader,
    IUnitOfWork unitOfWork,
    IPaymentEventSql events,
    IPaymentIntentSql intents,
    IEventPublisher publisher,
    TimeProvider time,
    ILogger<HandleStripeWebhookHandler> logger)
    : ICommandHandler<HandleStripeWebhookCommand, StripeWebhookResponse>
{
    private const string PaymentSucceeded = "payment_intent.succeeded";

    public async Task<Result<StripeWebhookResponse>> HandleAsync(HandleStripeWebhookCommand command, CancellationToken ct)
    {
        // Step 1: no database yet. Only an event that really comes from Stripe may touch it.
        var read = reader.Read(command.Body, command.SignatureHeader);
        if (read.IsFailure)
        {
            return read.Error;
        }

        var webhookEvent = read.Value;
        await unitOfWork.BeginAsync(ct);

        // Step 2: the unique stripe_event_id is the guard against a repeated notification.
        if (!await events.TryRecordAsync(webhookEvent, ct))
        {
            await unitOfWork.CommitAsync(ct);
            return Finish(WebhookOutcomes.Duplicate);
        }

        // Step 3 (and 4 of the table): any other type is only recorded.
        if (webhookEvent.Type != PaymentSucceeded)
        {
            await unitOfWork.CommitAsync(ct);
            return Finish(WebhookOutcomes.Recorded);
        }

        var intent = webhookEvent.IntentId is { } intentId ? await intents.FindAsync(intentId, ct) : null;
        if (intent is null)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(
                    "Payment succeeded in event {StripeEventId} matches no payment intent (metadata intent_id {IntentId})",
                    webhookEvent.EventId,
                    webhookEvent.IntentId);
            }

            await unitOfWork.CommitAsync(ct);
            return Finish(WebhookOutcomes.UnknownIntent);
        }

        // The amount is compared before anything becomes Paid: after, the booking would be Paid without a ticket,
        // which R6 forbids. Until refunds exist (M2-07) the event is kept, the intent stays Unpaid and the booking
        // stays AwaitingPayment.
        if (webhookEvent.Amount != intent.Amount)
        {
            if (logger.IsEnabled(LogLevel.Critical))
            {
                logger.LogCritical(
                    "Payment {StripeEventId} for intent {IntentId} paid {PaidAmount} but the intent asks {IntentAmount}; no ticket issued",
                    webhookEvent.EventId,
                    intent.IntentId,
                    webhookEvent.Amount,
                    intent.Amount);
            }

            await unitOfWork.CommitAsync(ct);
            return Finish(WebhookOutcomes.AmountMismatch);
        }

        // Step 3 of the table: Booking, Inventory, Payment and Ticketing all work in this transaction.
        await publisher.PublishAsync(
            new PaymentSucceededIntegrationEvent(
                Guid.CreateVersion7(), time.GetUtcNow(), intent.IntentId, intent.BookingId, intent.Amount),
            ct);

        await unitOfWork.CommitAsync(ct);
        return Finish(WebhookOutcomes.Processed);
    }

    private static StripeWebhookResponse Finish(string outcome) => new(outcome);
}
