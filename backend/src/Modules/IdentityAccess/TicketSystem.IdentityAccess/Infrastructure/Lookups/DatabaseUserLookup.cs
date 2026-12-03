using Dapper;

using Npgsql;

using TicketSystem.IdentityAccess.Contracts;

namespace TicketSystem.IdentityAccess.Infrastructure.Lookups;


/// <summary>The real <see cref="IUserLookup"/>: reads <c>identity.users</c> on its own short connection, read-only.</summary>
internal class DatabaseUserLookup(
    NpgsqlDataSource dataSource
    ) : IUserLookup
{

    public async Task<Guid?> FindIdByEmailAsync(string email, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);

        return await conn.QuerySingleOrDefaultAsync<Guid?>(
            new CommandDefinition(
                "SELECT id FROM identity.users WHERE email = @email",
                new { email = email.Trim().ToLowerInvariant() },
                cancellationToken: ct
            )
        );
    }
}
