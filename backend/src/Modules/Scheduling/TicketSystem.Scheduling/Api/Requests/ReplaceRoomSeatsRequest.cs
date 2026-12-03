using System.ComponentModel.DataAnnotations;

using TicketSystem.Scheduling.Application.Rooms;

namespace TicketSystem.Scheduling.Api.Requests;

/// <summary>Body of <c>PUT api/manager/rooms/{roomId}/seats</c>: the whole new layout, at least one seat.</summary>
public sealed record ReplaceRoomSeatsRequest([Required, MinLength(1)] IReadOnlyList<SeatRequest> Seats);
