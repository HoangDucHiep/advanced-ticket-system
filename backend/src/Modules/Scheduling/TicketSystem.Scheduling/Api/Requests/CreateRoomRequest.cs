using System.ComponentModel.DataAnnotations;

using TicketSystem.Scheduling.Application.Rooms;

namespace TicketSystem.Scheduling.Api.Requests;

/// <summary>Body of <c>POST api/manager/rooms</c>: a name and at least one seat.</summary>
public sealed record CreateRoomRequest(
    [Required] string Name,
    [Required, MinLength(1)] IReadOnlyList<SeatRequest> Seats);
