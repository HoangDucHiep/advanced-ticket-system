namespace TicketSystem.Inventory.Application.SeatManagement;

/// <summary>Cheap checks on a list of seat ids that need no database (B7, step 1).</summary>
internal static class SeatIdChecks
{
    /// <summary>Returns the ids that appear more than once, each once.</summary>
    public static IReadOnlyList<Guid> Duplicates(IReadOnlyList<Guid> seatIds) =>
        [.. seatIds.GroupBy(id => id).Where(group => group.Count() > 1).Select(group => group.Key)];
}
