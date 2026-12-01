using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Testing.Sample.Seats.Domain;

/// <summary>Error codes of the seat aggregate.</summary>
internal static class SeatErrors
{
    public static Error InvalidLabel { get; } = new()
    {
        Code = "SEAT_LABEL_INVALID",
        Title = "The seat label is not valid",
        Action = "Use a row letter and a number, such as A1.",
        Type = ErrorType.Validation,
    };

    public static Error NotFound { get; } = new()
    {
        Code = "SEAT_NOT_FOUND",
        Title = "The seat does not exist",
        Action = "Check the seat label.",
        Type = ErrorType.NotFound,
    };

    public static Error AlreadyClaimed { get; } = new()
    {
        Code = "SEAT_ALREADY_CLAIMED",
        Title = "The seat is already claimed",
        Action = "Pick another seat.",
        Type = ErrorType.Conflict,
    };
}
