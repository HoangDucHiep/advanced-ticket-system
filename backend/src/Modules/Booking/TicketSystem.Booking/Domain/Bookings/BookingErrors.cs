using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Booking.Domain.Bookings;

/// <summary>Error codes of the booking use cases (api-contract, "Booking").</summary>
internal static class BookingErrors
{
    /// <summary>One error for a missing showtime and for a showtime that is not on sale (FR-34).</summary>
    public static Error ShowtimeNotFound { get; } = new()
    {
        Code = "SHOWTIME_NOT_FOUND",
        Title = "The showtime does not exist",
        Action = "Pick another showtime.",
        Type = ErrorType.NotFound,
    };

    public static Error ShowtimeStarted { get; } = new()
    {
        Code = "SHOWTIME_STARTED",
        Title = "The showtime has already started",
        Action = "Pick another showtime.",
        Type = ErrorType.Conflict,
    };

    /// <summary>The ids are not seats of this showtime.</summary>
    public static Error InvalidSeats(IReadOnlyList<Guid> seatIds) => new()
    {
        Code = "INVALID_SEATS",
        Title = "Some seats do not belong to the showtime",
        Action = "Reload the seat map and pick seats of the showtime.",
        Type = ErrorType.BusinessRule,
        Extensions = new Dictionary<string, object?> { ["seatIds"] = seatIds },
    };

    /// <summary>The seats weigh more than a booking may (INV-03, BR-07).</summary>
    public static Error TooLarge(int requestedWeight) => new()
    {
        Code = "BOOKING_TOO_LARGE",
        Title = "A booking holds at most 6 seats; a couple seat counts as 2",
        Action = "Pick fewer seats.",
        Type = ErrorType.BusinessRule,
        Extensions = new Dictionary<string, object?>
        {
            ["maxSeats"] = SeatWeight.MaxPerBooking,
            ["requestedWeight"] = requestedWeight,
        },
    };

    /// <summary>Some seats are held, sold or blocked: none of the seats was held (FR-15).</summary>
    public static Error SeatsUnavailable(IReadOnlyList<Guid> unavailableSeatIds) => new()
    {
        Code = "SEATS_UNAVAILABLE",
        Title = "Some seats are no longer available",
        Action = "Pick other seats; none of the seats was held.",
        Type = ErrorType.Conflict,
        Extensions = new Dictionary<string, object?> { ["unavailableSeatIds"] = unavailableSeatIds },
    };

    /// <summary>One error for a missing booking and for a booking of someone else (FR-10).</summary>
    public static Error NotFound { get; } = new()
    {
        Code = "BOOKING_NOT_FOUND",
        Title = "The booking does not exist",
        Action = "Pick one of your own bookings.",
        Type = ErrorType.NotFound,
    };

    /// <summary>The hold ended: the seats may belong to someone else by now, so the booking cannot be paid.</summary>
    public static Error Expired { get; } = new()
    {
        Code = "BOOKING_EXPIRED",
        Title = "The booking has expired",
        Action = "Hold the seats again.",
        Type = ErrorType.Conflict,
    };

    public static Error AlreadyPaid { get; } = new()
    {
        Code = "BOOKING_ALREADY_PAID",
        Title = "The booking is already paid",
        Action = "Open your tickets.",
        Type = ErrorType.Conflict,
    };

    /// <summary>A cancelled booking has no seats any more.</summary>
    public static Error NotPayable { get; } = new()
    {
        Code = "BOOKING_NOT_PAYABLE",
        Title = "The booking cannot be paid",
        Action = "Hold the seats again.",
        Type = ErrorType.Conflict,
    };
}
