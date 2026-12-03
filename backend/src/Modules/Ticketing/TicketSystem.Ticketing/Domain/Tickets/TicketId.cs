using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.Ticketing.Domain.Tickets;

/// <summary>Typed id of a <see cref="Ticket"/>; it is the id the QR code carries (M2-09).</summary>
internal readonly record struct TicketId(Guid Value) : IEntityId<TicketId>
{
    /// <inheritdoc />
    public static TicketId From(Guid value) => new(value);
}
