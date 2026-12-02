using Microsoft.EntityFrameworkCore;

using Npgsql;

using TicketSystem.IdentityAccess.Application.Abstractions;
using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.IdentityAccess.Infrastructure.Configurations;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Infrastructure.Repositories;

/// <summary>EF Core implementation of <see cref="IUserRepository"/>.</summary>
internal sealed class UserRepository(IdentityDbContext db) : IUserRepository
{
    public Task<User?> GetByEmailAsync(Email email, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(user => user.Email == email, ct);

    public Task<bool> EmailExistsAsync(Email email, CancellationToken ct) =>
        db.Users.AnyAsync(user => user.Email == email, ct);

    public void Add(User user) => db.Users.Add(user);

    public async Task<Result> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: UserConfiguration.EmailUniqueIndex,
        })
        {
            // Only this one index is an expected business outcome (B2); any other unique violation is a bug and goes up.
            return UserErrors.EmailTaken;
        }
    }
}
