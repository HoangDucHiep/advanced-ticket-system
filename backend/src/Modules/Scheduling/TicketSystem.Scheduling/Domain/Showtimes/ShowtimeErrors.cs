using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Domain.Showtimes;

/// <summary>Error codes of the showtime aggregate (api-contract, "Scheduling").</summary>
internal static class ShowtimeErrors
{
    /// <summary>One error for a missing showtime and for a showtime of someone else.</summary>
    public static Error NotFound { get; } = new()
    {
        Code = "SHOWTIME_NOT_FOUND",
        Title = "The showtime does not exist",
        Action = "Pick one of your own showtimes.",
        Type = ErrorType.NotFound,
    };

    public static Error Overlap { get; } = new()
    {
        Code = "SHOWTIME_OVERLAP",
        Title = "Another showtime in this room is too close in time",
        Action = "Choose a start at least 15 minutes after the end of the previous showtime.",
        Type = ErrorType.Conflict,
    };

    public static Error NotEditable { get; } = new()
    {
        Code = "SHOWTIME_NOT_EDITABLE",
        Title = "The showtime can no longer be changed",
        Action = "Only a showtime that is not on sale can be edited, deleted or opened for sale.",
        Type = ErrorType.Conflict,
    };

    public static Error Started { get; } = new()
    {
        Code = "SHOWTIME_STARTED",
        Title = "The showtime has already started",
        Action = "Create a new showtime instead.",
        Type = ErrorType.Conflict,
    };

    public static Error MissingPrice { get; } = new()
    {
        Code = "MISSING_PRICE",
        Title = "A seat type in the room has no price",
        Action = "Give a price for every seat type the room has.",
        Type = ErrorType.BusinessRule,
    };

    public static Error NegativePrice { get; } = new()
    {
        Code = "NEGATIVE_PRICE",
        Title = "A price is negative",
        Action = "Use a price of zero or more.",
        Type = ErrorType.BusinessRule,
    };

    public static Error DuplicatePrice { get; } = new()
    {
        Code = "DUPLICATE_PRICE",
        Title = "A seat type has more than one price",
        Action = "Give each seat type exactly one price.",
        Type = ErrorType.BusinessRule,
    };

    public static Error StartsInPast { get; } = new()
    {
        Code = "STARTS_IN_PAST",
        Title = "The showtime starts in the past",
        Action = "Choose a start time in the future.",
        Type = ErrorType.BusinessRule,
    };

    public static Error EndsBeforeStart { get; } = new()
    {
        Code = "ENDS_BEFORE_START",
        Title = "The showtime ends before it starts",
        Action = "Choose an end time after the start time, or leave it out to use the movie's running time.",
        Type = ErrorType.BusinessRule,
    };
}
