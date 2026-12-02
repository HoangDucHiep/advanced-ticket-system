using TicketSystem.Shared.Abstractions.Domain;

namespace TicketSystem.IdentityAccess.Domain.Users;

/// <summary>Typed id of a <see cref="User"/>; also the <c>sub</c> claim of its access tokens.</summary>
internal readonly record struct UserId(Guid Value) : IEntityId<UserId>
{
    /// <inheritdoc />
    public static UserId From(Guid value) => new(value);
}
