using Dapper;

using TicketSystem.Booking.Application.Abstractions;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Booking.Infrastructure.Sql;

/// <summary>Reads <c>now()</c> of the database on the connection and transaction of the unit of work.</summary>
internal sealed class DatabaseClock(IUnitOfWork unitOfWork) : IDatabaseClock
{
    // Hand-written (C-20): a database function, not a table; the same value Inventory compares held_until with
    // (concurrency.md #2: expires_at is computed once from the database clock). now() is the start of the transaction.
    private const string Sql = "SELECT now()";

    public Task<DateTimeOffset> GetNowAsync(CancellationToken ct) =>
        unitOfWork.Connection.QuerySingleAsync<DateTimeOffset>(
            new CommandDefinition(Sql, transaction: unitOfWork.Transaction, cancellationToken: ct));
}
