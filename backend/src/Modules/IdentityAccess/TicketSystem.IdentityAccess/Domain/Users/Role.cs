namespace TicketSystem.IdentityAccess.Domain.Users;

/// <summary>
/// The four roles; stored as text. The names must equal the constants of the public <c>Roles</c> class, which are
/// the policy names and what the role contract returns (a unit test keeps the two in step).
/// </summary>
internal enum Role
{
    Customer,
    TheaterManager,
    GateStaff,
    Administrator,
}
