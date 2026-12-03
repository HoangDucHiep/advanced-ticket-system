namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>The seats that are blocked after <c>block</c>, in the order of the request.</summary>
public sealed record BlockedSeatsResponse(IReadOnlyList<Guid> Blocked);

/// <summary>The seats that are available again after <c>unblock</c>, in the order of the request.</summary>
public sealed record UnblockedSeatsResponse(IReadOnlyList<Guid> Unblocked);
