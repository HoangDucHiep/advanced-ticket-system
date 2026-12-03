using Microsoft.Extensions.Options;

using TicketSystem.Booking.Application.Abstractions;
using TicketSystem.Booking.Domain.Bookings;
using TicketSystem.Inventory.Contracts;
using TicketSystem.Scheduling.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Domain;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

using BookingAggregate = TicketSystem.Booking.Domain.Bookings.Booking;

namespace TicketSystem.Booking.Application.Holds;

/// <summary>
/// Holds n seats for a customer, all or none (concurrency.md #1, #2). One transaction: the showtime is read with
/// <c>FOR KEY SHARE</c>, the booking is checked in memory, then Inventory locks the seats in id order and holds them
/// all or none, and only then is the booking written. A failure before the booking is saved is a plain rollback, so
/// no seat is left held without a booking.
/// </summary>
internal sealed class HoldSeatsHandler(
    IUnitOfWork unitOfWork,
    IShowtimeLookup showtimes,
    ISeatInventory inventory,
    IDatabaseClock clock,
    IBookingRepository bookings,
    IOptions<HoldOptions> options)
    : ICommandHandler<HoldSeatsCommand, HoldSeatsResponse>
{
    public async Task<Result<HoldSeatsResponse>> HandleAsync(HoldSeatsCommand command, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        // Step 1: lock the showtime row against being cancelled while the hold is made (#14).
        var showtime = await showtimes.FindForHoldAsync(command.ShowtimeId, ct);
        if (showtime is not { Status: ShowtimeStatusDto.OnSale })
        {
            return BookingErrors.ShowtimeNotFound;
        }

        // One read of the database clock: it decides "started" and gives the expiry of both the booking and the seats.
        var now = await clock.GetNowAsync(ct);
        if (showtime.StartsAt <= now)
        {
            return BookingErrors.ShowtimeStarted;
        }

        // Step 2: label and type come from the server, never from the client.
        var found = await inventory.FindSeatsAsync(command.ShowtimeId, command.SeatIds, ct);
        if (found.Count != command.SeatIds.Count)
        {
            var foundIds = found.Select(seat => seat.SeatId).ToHashSet();
            return BookingErrors.InvalidSeats([.. command.SeatIds.Where(id => !foundIds.Contains(id))]);
        }

        var prices = showtime.Prices.ToDictionary(price => price.SeatType, price => price.Amount);
        var expiresAt = now + options.Value.HoldDuration;

        // Weight check (INV-03) before any lock on a seat is taken.
        var created = BookingAggregate.Hold(
            EntityId.New<BookingId>(),
            command.CustomerId,
            command.ShowtimeId,
            [.. found.Select(seat => new SeatToHold(seat.SeatId, seat.Label, seat.SeatType, prices[seat.SeatType]))],
            expiresAt,
            now);
        if (created.IsFailure)
        {
            return created.Error;
        }

        var booking = created.Value;

        // Steps 4 and 5b.1: all or none. The booking id is the hold id of the seats.
        var hold = await inventory.HoldAsync(command.ShowtimeId, command.SeatIds, booking.Id.Value, expiresAt, ct);
        if (!hold.Succeeded)
        {
            return BookingErrors.SeatsUnavailable(hold.UnavailableSeatIds);
        }

        // Steps 5b.3 to 5b.5: the booking, its lines and its history, in the same transaction as the hold.
        bookings.Add(booking);
        var saved = await bookings.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        await unitOfWork.CommitAsync(ct);
        return new HoldSeatsResponse(
            booking.Id.Value,
            booking.Status.ToString(),
            booking.ExpiresAt,
            [.. booking.Lines.Select(line => new BookingLineResponse(line.ShowtimeSeatId, line.SeatLabel, line.SeatType, line.Price))],
            booking.TotalAmount);
    }
}
