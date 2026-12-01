using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Testing.Sample.Seats.Application;

/// <summary>Claims the seat with the given label for a user.</summary>
public sealed record ClaimSeatCommand(string SeatLabel, Guid UserId) : ICommand<SeatClaimResponse>;

/// <summary>The seat after a successful claim.</summary>
public sealed record SeatClaimResponse(Guid SeatId, string SeatLabel, Guid ClaimedBy, DateTimeOffset ClaimedAt);
