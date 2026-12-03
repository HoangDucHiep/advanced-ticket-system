using Dapper;

using Npgsql;

using TicketSystem.IdentityAccess.Contracts;

namespace TicketSystem.IdentityAccess.Infrastructure.Lookups;

/// <summary>
/// The real <see cref="IUserRoleProvider"/>: reads <c>identity.users.role</c> on every call, so a role change takes
/// effect on the next request (BR-26). The Redis cache keyed by <c>role_version</c>
/// </summary>
internal sealed class DatabaseUserRoleProvider(NpgsqlDataSource dataSource) : IUserRoleProvider
{
    public async Task<string?> GetCurrentRoleAsync(Guid userId, CancellationToken ct)
    {
        // Raw SQL on its own short connection: authorization runs before any handler has begun the unit of work, and
        // the DbContext may not open a connection outside it (RequireUnitOfWorkInterceptor). Read-only.
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<string>(
            new CommandDefinition("SELECT role FROM identity.users WHERE id = @userId", new { userId }, cancellationToken: ct));
    }
}
