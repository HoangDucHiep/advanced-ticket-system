using TicketSystem.Scheduling.Domain.Rooms;
using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Scheduling.Domain.Showtimes;

/// <summary>Raised by <see cref="Showtime"/> when it is created. Stays inside Scheduling, which translates it for Inventory.</summary>
internal sealed record ShowtimeCreatedDomainEvent(ShowtimeId ShowtimeId, RoomId RoomId, DateTimeOffset OccurredAt)
    : IDomainEvent;
