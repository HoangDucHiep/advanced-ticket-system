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

    /// <summary>
    /// Policy that accepts a theater manager or an administrator: the endpoints of "the owner of the showtime, or an
    /// administrator" (api-contract). It is a policy name only, not a role, so it is not in <see cref="All"/>.
    /// </summary>
    public const string TheaterManagerOrAdministrator = "TheaterManagerOrAdministrator";

    /// <summary>Gets every role; one policy is registered for each.</summary>
    public static IReadOnlyList<string> All { get; } = [Customer, TheaterManager, GateStaff, Administrator];
}
