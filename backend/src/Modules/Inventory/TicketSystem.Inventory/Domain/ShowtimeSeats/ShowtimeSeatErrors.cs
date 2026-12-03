using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Inventory.Domain.ShowtimeSeats;

/// <summary>Error codes of the seat use cases (api-contract, "Inventory").</summary>
internal static class ShowtimeSeatErrors
{
    /// <summary>One error for a missing showtime, a showtime that is not on sale and a showtime of someone else (FR-32, FR-34).</summary>
    public static Error ShowtimeNotFound { get; } = new()
    {
        Code = "SHOWTIME_NOT_FOUND",
        Title = "The showtime does not exist",
        Action = "Pick another showtime.",
        Type = ErrorType.NotFound,
    };

    public static Error ShowtimeCancelled { get; } = new()
    {
        Code = "SHOWTIME_CANCELLED",
        Title = "The showtime was cancelled",
        Action = "Seats of a cancelled showtime cannot be changed.",
        Type = ErrorType.Conflict,
    };

    /// <summary>The ids are not seats of this showtime, or the same id is listed twice.</summary>
    public static Error InvalidSeats(IReadOnlyList<Guid> seatIds) => new()
    {
        Code = "INVALID_SEATS",
        Title = "Some seats do not belong to the showtime, or are listed twice",
        Action = "Reload the seat map and send each seat of the showtime once.",
        Type = ErrorType.BusinessRule,
        Extensions = new Dictionary<string, object?> { ["seatIds"] = seatIds },
    };

    /// <summary>A listed seat is held, sold or already blocked (INV-05): none of the seats was blocked.</summary>
    public static Error SeatsNotBlockable(IReadOnlyList<Guid> seatIds) => new()
    {
        Code = "SEATS_NOT_BLOCKABLE",
        Title = "Some seats are held, sold or already blocked",
        Action = "Leave these seats out; nothing was blocked.",
        Type = ErrorType.Conflict,
        Extensions = new Dictionary<string, object?> { ["seatIds"] = seatIds },
    };

    /// <summary>A listed seat is not blocked: none of the seats was released.</summary>
    public static Error SeatsNotUnblockable(IReadOnlyList<Guid> seatIds) => new()
    {
        Code = "SEATS_NOT_UNBLOCKABLE",
        Title = "Some seats are not blocked",
        Action = "Leave these seats out; nothing was released.",
        Type = ErrorType.Conflict,
        Extensions = new Dictionary<string, object?> { ["seatIds"] = seatIds },
    };
}
