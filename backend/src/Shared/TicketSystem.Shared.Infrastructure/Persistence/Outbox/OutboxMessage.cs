using System;

namespace TicketSystem.Shared.Infrastructure.Persistence.Outbox;

/// <summary>One row of a module outbox table; shape defined in data-model.md.</summary>
public sealed class OutboxMessage
{
    public long Id { get; private set; }
    public string Type { get; private set; } = "";
    public string Payload { get; private set; } = "{}";
    public DateTimeOffset AvailableAt { get; private set; }
    public int Attempts { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }
    public string? LastError { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public DateTimeOffset? DeadAt { get; private set; }
}
