using System.Diagnostics;

namespace TicketSystem.Testing;

/// <summary>
/// Runs N actions that really overlap (B18, concurrency.md): every task is created and parked at an asynchronous
/// barrier; only when the last one has arrived are all released together. Repeats for several rounds and
/// collects every result. The barrier does not block threads, so a large N cannot starve the thread pool.
/// </summary>
public static class ConcurrencyRunner
{
    /// <summary>
    /// Runs <paramref name="rounds"/> rounds of <paramref name="parallelism"/> overlapping calls of
    /// <paramref name="action"/> (arguments: round, worker; both zero-based) and returns all results,
    /// grouped by round, in worker order.
    /// </summary>
    public static async Task<IReadOnlyList<T>> RunAsync<T>(
        int parallelism, int rounds, Func<int, int, Task<T>> action)
    {
        var run = await RunWithStatsAsync(parallelism, rounds, action);
        return run.Results;
    }

    /// <summary>Same as <see cref="RunAsync{T}"/>, and also reports how much the calls of each round overlapped.</summary>
    public static async Task<ConcurrencyRun<T>> RunWithStatsAsync<T>(
        int parallelism, int rounds, Func<int, int, Task<T>> action)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(parallelism, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(rounds, 1);
        ArgumentNullException.ThrowIfNull(action);

        var results = new List<T>(parallelism * rounds);
        var stats = new List<RoundStats>(rounds);

        for (var round = 0; round < rounds; round++)
        {
            var gate = new AsyncBarrier(parallelism);
            var inFlight = 0;
            var maxInFlight = 0;
            var firstStart = long.MaxValue;
            var lastStart = long.MinValue;

            var tasks = Enumerable.Range(0, parallelism).Select(worker => Task.Run(async () =>
            {
                await gate.SignalAndWaitAsync();

                var now = Stopwatch.GetTimestamp();
                Extremes.Min(ref firstStart, now);
                Extremes.Max(ref lastStart, now);
                Extremes.Max(ref maxInFlight, Interlocked.Increment(ref inFlight));
                try
                {
                    return await action(round, worker);
                }
                finally
                {
                    Interlocked.Decrement(ref inFlight);
                }
            })).ToArray();

            results.AddRange(await Task.WhenAll(tasks));
            stats.Add(new RoundStats(maxInFlight, Stopwatch.GetElapsedTime(firstStart, lastStart)));
        }

        return new ConcurrencyRun<T>(results, stats);
    }
}

/// <summary>All results of a run, and the overlap evidence of each round.</summary>
public sealed record ConcurrencyRun<T>(IReadOnlyList<T> Results, IReadOnlyList<RoundStats> Rounds);

/// <summary>Overlap evidence of one round: the highest number of calls in flight at once, and the start spread.</summary>
public sealed record RoundStats(int MaxInFlight, TimeSpan StartSpread);

/// <summary>A one-shot barrier that does not block threads: the last participant to arrive releases everyone.</summary>
internal sealed class AsyncBarrier(int participants)
{
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _arrived;

    public Task SignalAndWaitAsync()
    {
        if (Interlocked.Increment(ref _arrived) == participants)
        {
            _released.SetResult();
        }

        return _released.Task;
    }
}

internal static class Extremes
{
    public static void Max(ref int target, int value)
    {
        int current;
        while (value > (current = Volatile.Read(ref target)))
        {
            if (Interlocked.CompareExchange(ref target, value, current) == current)
            {
                return;
            }
        }
    }

    public static void Max(ref long target, long value)
    {
        long current;
        while (value > (current = Volatile.Read(ref target)))
        {
            if (Interlocked.CompareExchange(ref target, value, current) == current)
            {
                return;
            }
        }
    }

    public static void Min(ref long target, long value)
    {
        long current;
        while (value < (current = Volatile.Read(ref target)))
        {
            if (Interlocked.CompareExchange(ref target, value, current) == current)
            {
                return;
            }
        }
    }
}
