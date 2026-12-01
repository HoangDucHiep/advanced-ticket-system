using Serilog.Formatting;
using Serilog.Formatting.Compact;

namespace TicketSystem.Shared.Infrastructure.Observability;

/// <summary>The one log format of the system: one JSON object per line, readable by <c>docker logs</c> and by tests.</summary>
public static class LogFormatting
{
    /// <summary>
    /// Compact JSON (CLEF) with the message already rendered: <c>@t</c> time, <c>@m</c> message, <c>@l</c> level,
    /// <c>@tr</c> W3C trace id, <c>@sp</c> span id, plus every log property as its own field.
    /// </summary>
    public static ITextFormatter Json { get; } = new RenderedCompactJsonFormatter();
}
