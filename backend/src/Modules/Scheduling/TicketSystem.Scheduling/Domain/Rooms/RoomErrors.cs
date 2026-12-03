using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Domain.Rooms;

/// <summary>Error codes of the room aggregate.</summary>
internal static class RoomErrors
{
    /// <summary>One error for a missing room and for a room of someone else.</summary>
    public static Error NotFound { get; } = new()
    {
        Code = "ROOM_NOT_FOUND",
        Title = "The room does not exist",
        Action = "Pick one of your own rooms.",
        Type = ErrorType.NotFound,
    };

    public static Error NameTaken { get; } = new()
    {
        Code = "ROOM_NAME_TAKEN",
        Title = "You already have a room with this name",
        Action = "Choose another name for the room.",
        Type = ErrorType.Conflict,
    };

    public static Error HasActiveShowtimes { get; } = new()
    {
        Code = "ROOM_HAS_ACTIVE_SHOWTIMES",
        Title = "The room still has showtimes that have not ended",
        Action = "Wait until they end, or cancel or delete them, then change the seat layout.",
        Type = ErrorType.Conflict,
    };

    public static Error DuplicateSeatPosition { get; } = new()
    {
        Code = "DUPLICATE_SEAT_POSITION",
        Title = "Two seats have the same row and number",
        Action = "Give every seat its own row and number.",
        Type = ErrorType.BusinessRule,
    };

    public static Error InvalidSeatType { get; } = new()
    {
        Code = "INVALID_SEAT_TYPE",
        Title = "The seat type is not known",
        Action = "Use Standard, Couple or VIP.",
        Type = ErrorType.BusinessRule,
    };
}
