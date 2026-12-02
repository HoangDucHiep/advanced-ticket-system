using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Domain.Users;

/// <summary>Error codes of the user aggregate</summary>
internal static class UserErrors
{
    public static Error EmailInvalid { get; } = new()
    {
        Code = "VALIDATION_FAILED",
        Title = "The email address is not valid",
        Action = "Enter an email address such as name@example.com.",
        Type = ErrorType.Validation,
    };

    public static Error EmailTaken { get; } = new()
    {
        Code = "EMAIL_TAKEN",
        Title = "This email is already registered",
        Action = "Log in, or register with another email address.",
        Type = ErrorType.Conflict,
    };

    /// <summary>One error for a wrong password and for an unknown email, so a caller cannot probe which emails exist.</summary>
    public static Error InvalidCredentials { get; } = new()
    {
        Code = "INVALID_CREDENTIALS",
        Title = "The email or password is wrong",
        Action = "Check the email and password and try again.",
        Type = ErrorType.Unauthorized,
    };

    public static Error NotFound { get; } = new()
    {
        Code = "USER_NOT_FOUND",
        Title = "The user does not exist",
        Action = "Log in again.",
        Type = ErrorType.NotFound,
    };
}
