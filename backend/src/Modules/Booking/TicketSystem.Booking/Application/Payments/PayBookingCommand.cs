using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Booking.Application.Payments;

/// <summary>Starts (or repeats) the payment of a booking of the customer (FR-03).</summary>
public sealed record PayBookingCommand(Guid CustomerId, Guid BookingId) : ICommand<BookingPaymentResponse>;

/// <summary>What the client needs to pay: the intent and the secret to give Stripe.js.</summary>
public sealed record BookingPaymentResponse(Guid IntentId, string ClientSecret, long Amount, string Currency, string Status);
