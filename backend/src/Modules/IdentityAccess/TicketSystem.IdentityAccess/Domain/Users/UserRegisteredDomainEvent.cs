using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.IdentityAccess.Domain.Users;

/// <summary>Raised by <see cref="User"/> when it is created. Stays inside the module; nothing listens yet.</summary>
internal sealed record UserRegisteredDomainEvent(UserId UserId, string Email, DateTimeOffset OccurredAt)
    : IDomainEvent;
