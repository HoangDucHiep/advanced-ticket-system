using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.IdentityAccess.Application.Register;

/// <summary>Registers a new <c>Customer</c>.</summary>
public sealed record RegisterUserCommand(string Email, string Password) : ICommand<UserResponse>;
