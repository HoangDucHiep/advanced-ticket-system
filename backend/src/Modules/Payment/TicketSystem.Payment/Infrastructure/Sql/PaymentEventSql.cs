using Dapper;

using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Payment.Infrastructure.Sql;

/// <summary>Hand-written SQL on <c>payment.payment_events</c>, on the connection and transaction of the unit of work.</summary>
internal sealed class PaymentEventSql(IUnitOfWork unitOfWork) : IPaymentEventSql
{
    // Hand-written (C-20, data-model "Câu SQL tay" #5, concurrency.md #7 step 2): ON CONFLICT (stripe_event_id) DO NOTHING
    // RETURNING id is the whole defence against a repeated notification, and it sits in the business transaction. A
    // second transaction with the same id waits on the unique index until the first commits, then inserts nothing. EF
    // would throw on the violation and break the transaction. intent_id is looked up in the same statement, so the
    // event keeps no id of an intent that does not exist. The casts give the nulls a type, and the payload is stored
    // as sent, as jsonb.
    private const string Record = """
        INSERT INTO payment.payment_events (stripe_event_id, intent_id, type, amount, payload, received_at)
        VALUES (
            @eventId,
            (SELECT id FROM payment.payment_intents WHERE id = @intentId::uuid),
            @type,
            @amount::bigint,
            @payload::jsonb,
            now())
        ON CONFLICT (stripe_event_id) DO NOTHING
        RETURNING id
        """;

    /// <inheritdoc />
    public async Task<bool> TryRecordAsync(WebhookEvent webhookEvent, CancellationToken ct)
    {
        var id = await unitOfWork.Connection.ExecuteScalarAsync<long?>(new CommandDefinition(
            Record,
            new
            {
                eventId = webhookEvent.EventId,
                intentId = webhookEvent.IntentId,
                type = webhookEvent.Type,
                amount = webhookEvent.Amount,
                payload = webhookEvent.Payload,
            },
            unitOfWork.Transaction,
            cancellationToken: ct));
        return id is not null;
    }
}
