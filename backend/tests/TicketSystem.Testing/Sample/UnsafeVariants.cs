using TicketSystem.Testing.Sample.Seats.Application;
using TicketSystem.Testing.Sample.Seats.Infrastructure;

namespace TicketSystem.Testing.Sample;

/// <summary>
/// The negative controls (concurrency.md): the setting <c>Concurrency:UnsafeVariant</c> names a WRONG implementation
/// of an interface. Only <see cref="ApiFactory"/> sets the flag and only this test assembly reads it: no production
/// code knows it exists, so no production build can ever run a broken mechanism.
/// </summary>
public static class UnsafeVariants
{
    /// <summary>The configuration key.</summary>
    public const string SettingName = "Concurrency:UnsafeVariant";

    /// <summary>Seat claim by plain read-then-write, with no lock: two overlapping claims both succeed.</summary>
    public const string SeatReadThenWrite = "seat-read-then-write";

    /// <summary>Gets the implementation of <see cref="ISeatRepository"/> for a variant name (null or empty = correct).</summary>
    internal static Type SeatRepositoryFor(string? variant) => variant switch
    {
        null or "" => typeof(SeatRepository),
        SeatReadThenWrite => typeof(UnsafeSeatRepository),
        _ => throw new InvalidOperationException(
            $"Unknown {SettingName} '{variant}'. Known: {SeatReadThenWrite}."),
    };
}
