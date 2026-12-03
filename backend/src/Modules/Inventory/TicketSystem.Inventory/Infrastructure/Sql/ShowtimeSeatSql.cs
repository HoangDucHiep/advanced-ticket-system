using Dapper;

using TicketSystem.Inventory.Application.Abstractions;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Persistence;

namespace TicketSystem.Inventory.Infrastructure.Sql;

/// <summary>
/// Hand-written SQL that creates and removes the seats of a showtime on the connection and transaction of the unit of
/// work (D7). Implements the Application port <see cref="IShowtimeSeatSql"/>, so handlers never see this class.
/// </summary>
internal sealed class ShowtimeSeatSql(IUnitOfWork unitOfWork) : IShowtimeSeatSql
{
    // Hand-written because EF cannot insert from arrays: unnest turns five parallel arrays into rows, so the
    // statement and the round trip are the same for 10 seats or 300.
    private const string InsertSeats = """
        INSERT INTO inventory.showtime_seats (id, showtime_id, room_seat_id, row_label, seat_number, seat_type, status)
        SELECT seat.id, @showtimeId, seat.room_seat_id, seat.row_label, seat.seat_number, seat.seat_type, 'Available'
        FROM unnest(@ids, @roomSeatIds, @rowLabels, @seatNumbers, @seatTypes)
            AS seat(id, room_seat_id, row_label, seat_number, seat_type)
        """;

    // Hand-written for symmetry with the insert: the seats of a showtime are written by SQL only.
    private const string DeleteSeats = "DELETE FROM inventory.showtime_seats WHERE showtime_id = @showtimeId";

    /// <inheritdoc />
    public Task<int> InsertAsync(Guid showtimeId, IReadOnlyList<RoomSeatDto> roomSeats, CancellationToken ct) =>
        unitOfWork.Connection.ExecuteAsync(new CommandDefinition(
            InsertSeats,
            new
            {
                showtimeId,
                ids = roomSeats.Select(_ => Guid.CreateVersion7()).ToArray(),
                roomSeatIds = roomSeats.Select(seat => seat.RoomSeatId).ToArray(),
                rowLabels = roomSeats.Select(seat => seat.RowLabel).ToArray(),
                seatNumbers = roomSeats.Select(seat => seat.SeatNumber).ToArray(),
                seatTypes = roomSeats.Select(seat => seat.SeatType).ToArray(),
            },
            unitOfWork.Transaction,
            cancellationToken: ct));

    /// <inheritdoc />
    public Task<int> DeleteAsync(Guid showtimeId, CancellationToken ct) =>
        unitOfWork.Connection.ExecuteAsync(new CommandDefinition(
            DeleteSeats, new { showtimeId }, unitOfWork.Transaction, cancellationToken: ct));
}
