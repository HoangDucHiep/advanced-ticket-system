using Microsoft.Extensions.Logging;

using TicketSystem.Booking.Application.Abstractions;
using TicketSystem.Booking.Contracts;
using TicketSystem.Inventory.Contracts;
using TicketSystem.Payment.Contracts;
using TicketSystem.Shared.Abstractions.Events;

namespace TicketSystem.Booking.Application.Payments;

/// <summary>
/// Reacts to a payment that succeeded (R4, concurrency.md #7, step 3), inside the transaction of the webhook. Lock order:
/// the booking row first, then the seats, then the intent; the tickets are inserted last by Ticketing. The steps after the
/// <c>-&gt; Paid</c> update only run when it won, so a late or repeated payment changes nothing here.
/// </summary>
internal sealed class PaymentSucceededHandler(
    IBookingPaymentSql bookings,
    IDatabaseClock clock,
    ISeatInventory inventory,
    IPayments payments,
    IEventPublisher events,
    ILogger<PaymentSucceededHandler> logger)
    : IEventHandler<PaymentSucceededIntegrationEvent>
{
    public async Task HandleAsync(PaymentSucceededIntegrationEvent @event, CancellationToken ct)
    {
        var paid = await bookings.MarkPaidAsync(@event.BookingId, ct);
        if (paid is null)
        {
            // Expired, cancelled or already paid: no ticket, no seat change. The money was taken, so refunding it is
            // M2-07's job; until then the event is recorded and this warning is the trace.
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(
                    "Payment of intent {IntentId} succeeded but booking {BookingId} cannot become Paid; no ticket issued",
                    @event.IntentId,
                    @event.BookingId);
            }

            return;
        }

        await bookings.AddPaidHistoryAsync(@event.BookingId, ct);

        // The booking id is the hold id of its seats. Fewer seats sold than lines happens only at the edge of expiry:
        // now() is the start of this transaction, so the booking still looked valid, while a new hold that started
        // after held_until took a seat first. Throw, so the whole payment rolls back (500) instead of committing a Paid
        // booking that lacks a seat; Stripe sends the event again, the booking has expired by then, no ticket is issued
        // and the money is refunded (M2-07).
        var lines = await bookings.GetLinesAsync(@event.BookingId, ct);
        var sold = await inventory.SellAsync(@event.BookingId, ct);
        if (sold.Count != lines.Count)
        {
            throw new InvalidOperationException(
                $"Sold {sold.Count} seats for booking {@event.BookingId} that has {lines.Count} lines.");
        }

        // The intent was Unpaid when the webhook read it, and this transaction holds the booking, so it cannot have moved.
        // false means the intent is in a state that contradicts a booking that was just waiting for payment: a bug.
        if (!await payments.CaptureAsync(@event.IntentId, ct))
        {
            throw new InvalidOperationException(
                $"Payment intent {@event.IntentId} was not Unpaid although booking {@event.BookingId} was awaiting payment.");
        }

        var now = await clock.GetNowAsync(ct);
        await events.PublishAsync(
            new BookingPaidIntegrationEvent(
                Guid.CreateVersion7(),
                now,
                @event.BookingId,
                paid.CustomerId,
                paid.ShowtimeId,
                [.. lines.Select(line => new PaidSeatDto(line.ShowtimeSeatId, line.SeatLabel))]),
            ct);
    }
}
