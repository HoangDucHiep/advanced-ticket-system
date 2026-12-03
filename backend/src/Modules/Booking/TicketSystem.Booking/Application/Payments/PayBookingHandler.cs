using TicketSystem.Booking.Application.Abstractions;
using TicketSystem.Booking.Domain.Bookings;
using TicketSystem.Payment.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Booking.Application.Payments;

/// <summary>
/// Starts the payment of a booking (R4, ADR-0006). Two phases on purpose: first one transaction that checks the booking
/// and makes (or finds) the intent, then, after it committed, the call to Stripe, which never runs inside a
/// transaction. Calling again returns the same intent, and the provider is called only while it has not answered yet.
/// </summary>
internal sealed class PayBookingHandler(
    IUnitOfWork unitOfWork,
    IBookingPaymentSql bookings,
    IPayments payments)
    : ICommandHandler<PayBookingCommand, BookingPaymentResponse>
{
    public async Task<Result<BookingPaymentResponse>> HandleAsync(PayBookingCommand command, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        // No lock on the booking: if it expires or is cancelled right after this read, the intent is still harmless. A
        // payment that arrives later fails the -> Paid step (expires_at > now()) and is refunded (M2-07), never ticketed.
        var booking = await bookings.FindForPaymentAsync(command.BookingId, command.CustomerId, ct);
        if (booking is null)
        {
            return BookingErrors.NotFound;
        }

        var status = Enum.Parse<BookingStatus>(booking.Status);
        if (status == BookingStatus.Paid)
        {
            return BookingErrors.AlreadyPaid;
        }

        if (status == BookingStatus.Cancelled)
        {
            return BookingErrors.NotPayable;
        }

        if (status == BookingStatus.Expired || booking.Elapsed)
        {
            return BookingErrors.Expired;
        }

        var intent = await payments.EnsureIntentAsync(command.BookingId, booking.TotalAmount, ct);
        await unitOfWork.CommitAsync(ct);

        if (intent.ClientSecret is null)
        {
            var connected = await payments.ConnectProviderAsync(intent.IntentId, ct);
            if (connected.IsFailure)
            {
                return connected.Error;
            }

            intent = connected.Value;
        }

        return new BookingPaymentResponse(
            intent.IntentId,
            intent.ClientSecret ?? throw new InvalidOperationException("A connected intent has a client secret."),
            intent.Amount,
            intent.Currency,
            intent.Status);
    }
}
