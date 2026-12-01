namespace TicketSystem.Testing.Sample.Audit;

/// <summary>A row the second sample module writes when it hears about a claimed seat.</summary>
public sealed class AuditEntry
{
    /// <summary>Gets or sets the id.</summary>
    public Guid Id { get; set; }

    /// <summary>Gets or sets what happened.</summary>
    public string Kind { get; set; } = "";

    /// <summary>Gets or sets what it happened to.</summary>
    public string Subject { get; set; } = "";

    /// <summary>Gets or sets when it happened.</summary>
    public DateTimeOffset RecordedAt { get; set; }
}
