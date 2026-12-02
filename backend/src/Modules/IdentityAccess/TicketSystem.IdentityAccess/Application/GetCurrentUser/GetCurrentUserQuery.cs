using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.IdentityAccess.Application.GetCurrentUser;

/// <summary>Reads the caller (from <c>ICurrentUser</c>) with the role they have right now.</summary>
public sealed record GetCurrentUserQuery : IQuery<UserResponse>;
