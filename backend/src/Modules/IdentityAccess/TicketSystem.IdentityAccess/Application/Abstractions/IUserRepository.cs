using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Application.Abstractions;

/// <summary>Loads and saves the <see cref="User"/> aggregate (B8). Reads need an active unit of work.</summary>
internal interface IUserRepository
{
    /// <summary>Loads the user with this email, or <c>null</c>.</summary>
    Task<User?> GetByEmailAsync(Email email, CancellationToken ct);

    /// <summary>Returns whether a user with this email exists.</summary>
    Task<bool> EmailExistsAsync(Email email, CancellationToken ct);

    /// <summary>Tracks a new user; nothing is written until <see cref="SaveChangesAsync"/>.</summary>
    void Add(User user);

    /// <summary>
    /// Writes the tracked changes. A concurrent registration of the same email fails here, not at
    /// <see cref="EmailExistsAsync"/>, and comes back as <c>EMAIL_TAKEN</c>. The caller commits afterwards.
    /// </summary>
    Task<Result> SaveChangesAsync(CancellationToken ct);
}
