using Dapper;

using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Contracts;
using TicketSystem.Payment.Domain.Intents;
using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Payment.Infrastructure.Sql;

/// <summary>
/// Hand-written SQL on <c>payment.payment_intents</c>, on the connection and transaction of the unit of work the
/// caller began (D7, B8). Every state change carries its source state in the <c>WHERE</c>.
/// </summary>
internal sealed class PaymentIntentSql(IUnitOfWork unitOfWork) : IPaymentIntentSql
{
    // Hand-written (C-20, data-model "Câu SQL tay" #5): EF would throw on the unique violation of a second "pay" and the
    // exception would poison the open transaction. ON CONFLICT (booking_id) DO NOTHING turns the conflict into a
    // normal outcome (INV-05: one booking, one intent). No RETURNING: on conflict it returns nothing, so the intent is
    // read by the next statement, which in READ COMMITTED sees a concurrent insert that committed meanwhile.
    private const string Insert = """
        INSERT INTO payment.payment_intents (id, booking_id, amount, currency, status, created_at)
        VALUES (@id, @bookingId, @amount, 'VND', 'Unpaid', now())
        ON CONFLICT (booking_id) DO NOTHING
        """;

    // Hand-written (C-20): a flat DTO, no aggregate to rebuild. The client secret is the only provider detail it carries.
    private const string SelectColumns = """
        SELECT id AS IntentId, booking_id AS BookingId, amount, currency, status, stripe_client_secret AS ClientSecret
        FROM payment.payment_intents
        """;

    private const string SelectByBooking = SelectColumns + " WHERE booking_id = @bookingId";

    private const string SelectById = SelectColumns + " WHERE id = @intentId";

    // Hand-written (C-20, concurrency.md #7 step 3a, data-model "Câu SQL tay" #2): the source state is the condition, so
    // of two events that both say "paid" only the first changes the row; 0 rows tells the caller it was not Unpaid.
    private const string Capture = """
        UPDATE payment.payment_intents
        SET status = 'Captured', captured_at = now()
        WHERE id = @intentId AND status = 'Unpaid'
        """;

    // Hand-written (C-20): COALESCE keeps the ids that are already stored, so two requests that raced to Stripe with the
    // same idempotency key (and got the same answer) cannot overwrite each other. RETURNING gives the row as it is.
    private const string SaveProviderIds = """
        UPDATE payment.payment_intents
        SET stripe_payment_intent_id = COALESCE(stripe_payment_intent_id, @providerIntentId),
            stripe_client_secret = COALESCE(stripe_client_secret, @clientSecret)
        WHERE id = @intentId
        RETURNING id AS IntentId, booking_id AS BookingId, amount, currency, status, stripe_client_secret AS ClientSecret
        """;

    /// <inheritdoc />
    public async Task<PaymentIntentDto> EnsureAsync(Guid bookingId, long amount, CancellationToken ct)
    {
        await unitOfWork.Connection.ExecuteAsync(new CommandDefinition(
            Insert,
            new { id = EntityId.New<PaymentIntentId>().Value, bookingId, amount },
            unitOfWork.Transaction,
            cancellationToken: ct));

        return await unitOfWork.Connection.QuerySingleAsync<PaymentIntentDto>(new CommandDefinition(
            SelectByBooking, new { bookingId }, unitOfWork.Transaction, cancellationToken: ct));
    }

    /// <inheritdoc />
    public Task<PaymentIntentDto?> FindAsync(Guid intentId, CancellationToken ct) =>
        unitOfWork.Connection.QuerySingleOrDefaultAsync<PaymentIntentDto>(new CommandDefinition(
            SelectById, new { intentId }, unitOfWork.Transaction, cancellationToken: ct));

    /// <inheritdoc />
    public Task<PaymentIntentDto?> FindByBookingAsync(Guid bookingId, CancellationToken ct) =>
        unitOfWork.Connection.QuerySingleOrDefaultAsync<PaymentIntentDto>(new CommandDefinition(
            SelectByBooking, new { bookingId }, unitOfWork.Transaction, cancellationToken: ct));

    /// <inheritdoc />
    public async Task<bool> CaptureAsync(Guid intentId, CancellationToken ct) =>
        await unitOfWork.Connection.ExecuteAsync(new CommandDefinition(
            Capture, new { intentId }, unitOfWork.Transaction, cancellationToken: ct)) == 1;

    /// <inheritdoc />
    public Task<PaymentIntentDto?> SaveProviderIdsAsync(
        Guid intentId, string providerIntentId, string clientSecret, CancellationToken ct) =>
        unitOfWork.Connection.QuerySingleOrDefaultAsync<PaymentIntentDto>(new CommandDefinition(
            SaveProviderIds,
            new { intentId, providerIntentId, clientSecret },
            unitOfWork.Transaction,
            cancellationToken: ct));
}
