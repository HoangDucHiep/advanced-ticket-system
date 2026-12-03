using System.ComponentModel.DataAnnotations;

namespace TicketSystem.Inventory.Api.Requests;

/// <summary>Body of <c>block</c> and <c>unblock</c>: the seats to change, from 1 to 500. Syntax is checked here (B5).</summary>
public sealed record SeatIdsRequest([Required, MinLength(1), MaxLength(500)] IReadOnlyList<Guid> SeatIds);
