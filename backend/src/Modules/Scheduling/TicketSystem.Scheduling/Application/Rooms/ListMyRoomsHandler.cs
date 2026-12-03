using Dapper;

using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Scheduling.Application.Rooms;

/// <summary>
/// Read side (B8): Dapper on the connection of the unit of work, no aggregate and no DbContext, so this layer does not
/// depend on Infrastructure or EF Core.
/// </summary>
internal sealed class ListMyRoomsHandler(IUnitOfWork unitOfWork)
    : IQueryHandler<ListMyRoomsQuery, IReadOnlyList<RoomResponse>>
{
    // Hand-written (C-20): a projection with a seat count, straight into the DTO. EF would bring a DbContext into the
    // Application layer, which must not depend on Infrastructure (B8).
    private const string Sql = """
        SELECT r.id, r.name, (SELECT count(*)::int FROM scheduling.room_seats s WHERE s.room_id = r.id) AS SeatCount
        FROM scheduling.rooms r
        WHERE r.owner_id = @ownerId
        ORDER BY r.name
        """;

    public async Task<Result<IReadOnlyList<RoomResponse>>> HandleAsync(ListMyRoomsQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var rooms = (await unitOfWork.Connection.QueryAsync<RoomResponse>(new CommandDefinition(
            Sql, new { ownerId = query.OwnerId }, unitOfWork.Transaction, cancellationToken: ct))).ToList();

        return Result<IReadOnlyList<RoomResponse>>.Success(rooms);
    }
}
