using System.Collections.Concurrent;
using System.Text.Json;

using Serilog.Core;
using Serilog.Events;

using TicketSystem.Shared.Infrastructure.Observability;

namespace TicketSystem.IntegrationTests.Observability;

/// <summary>
/// In-memory log sink. Each event is rendered with the production formatter (<see cref="LogFormatting.Json"/>),
/// the same one the console sink uses, so a line that parses here is a line that parses in <c>docker logs</c>.
/// </summary>
public sealed class CapturingSink : ILogEventSink
{
    private readonly ConcurrentQueue<string> _lines = new();

    public IReadOnlyCollection<string> Lines => _lines;

    public void Emit(LogEvent logEvent)
    {
        using var writer = new StringWriter();
        LogFormatting.Json.Format(logEvent, writer);
        _lines.Enqueue(writer.ToString());
    }

    /// <summary>
    /// Waits for a JSON log line matching <paramref name="match"/>. The request-completion line can be written a
    /// moment after the client already has the response, hence the polling.
    /// </summary>
    public async Task<JsonElement> WaitForAsync(Func<JsonElement, bool> match, string because)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            foreach (var line in _lines)
            {
                var json = JsonDocument.Parse(line).RootElement;
                if (match(json))
                {
                    return json;
                }
            }

            await Task.Delay(100);
        }

        throw new InvalidOperationException(
            $"No log line {because}. Captured {_lines.Count} lines:{Environment.NewLine}{string.Join(Environment.NewLine, _lines)}");
    }
}
