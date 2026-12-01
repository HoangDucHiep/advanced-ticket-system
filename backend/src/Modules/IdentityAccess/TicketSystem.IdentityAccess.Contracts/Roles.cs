namespace TicketSystem.IdentityAccess.Contracts;

/// <summary>
/// The four roles. Each authorization policy has the same name as its role, so
/// <c>[Authorize(Policy = Roles.Administrator)]</c> reads naturally.
/// </summary>
public static class Roles
{
    public const string Customer = "Customer";
    public const string TheaterManager = "TheaterManager";
    public const string GateStaff = "GateStaff";
    public const string Administrator = "Administrator";

    /// <summary>Gets every role; one policy is registered for each.</summary>
    public static IReadOnlyList<string> All { get; } = [Customer, TheaterManager, GateStaff, Administrator];
}
