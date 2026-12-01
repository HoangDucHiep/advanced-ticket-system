namespace TicketSystem.Testing.Sample.Seats.Infrastructure;

/// <summary>
/// Test hook (concurrency.md): a pause between reading a seat and writing it, so a second request arrives while the
/// first is still in that window. The test never relies on scheduling luck to get an overlap.
/// </summary>
public sealed class SeatClaimGap
{
    /// <summary>Gets or sets the pause.</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(100);

    internal Task WaitAsync(CancellationToken cancellationToken) =>
        Duration > TimeSpan.Zero ? Task.Delay(Duration, cancellationToken) : Task.CompletedTask;
}
