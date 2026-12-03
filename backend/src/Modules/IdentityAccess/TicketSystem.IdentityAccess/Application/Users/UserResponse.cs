namespace TicketSystem.IdentityAccess.Application.Users;

/// <summary>A user as the API shows it. Never carries the password hash (C-12).</summary>
public sealed record UserResponse(Guid Id, string Email, string Role);
