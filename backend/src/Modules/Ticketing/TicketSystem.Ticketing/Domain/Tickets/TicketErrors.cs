using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Ticketing.Domain.Tickets;

/// <summary>Error codes of the ticket use cases (api-contract, "Ticketing").</summary>
internal static class TicketErrors
{
    /// <summary>
    /// One error for a booking that does not exist, one of someone else, and one that has no tickets (not paid): the
    /// answer must not tell a stranger which bookings exist (FR-10).
    /// </summary>
    public static Error BookingNotFound { get; } = new()
    {
        Code = "BOOKING_NOT_FOUND",
        Title = "The booking does not exist or has no tickets",
        Action = "Pick one of your own paid bookings.",
        Type = ErrorType.NotFound,
    };
}
