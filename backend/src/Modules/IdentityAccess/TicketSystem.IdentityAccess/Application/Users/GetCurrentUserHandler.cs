using Dapper;

using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Application.Users;

/// <summary>
/// Read side (B8): Dapper on the connection of the unit of work, no aggregate and no DbContext, so this layer does not
/// depend on Infrastructure or EF Core. The role comes from <see cref="ICurrentUser"/>, the same answer the
/// authorization policies get, never from the token.
/// </summary>
internal sealed class GetCurrentUserHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser)
    : IQueryHandler<GetCurrentUserQuery, UserResponse>
{
    // Hand-written (C-20): a one-column read that goes straight into the DTO. EF would bring a DbContext into the
    // Application layer, which must not depend on Infrastructure (B8).
    private const string EmailOfUser = "SELECT email FROM identity.users WHERE id = @userId";

    public async Task<Result<UserResponse>> HandleAsync(GetCurrentUserQuery query, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
        {
            return UserErrors.NotFound;
        }

        await unitOfWork.BeginAsync(ct);

        var email = await unitOfWork.Connection.QuerySingleOrDefaultAsync<string>(new CommandDefinition(
            EmailOfUser, new { userId }, unitOfWork.Transaction, cancellationToken: ct));
        var role = await currentUser.GetRoleAsync(ct);

        return email is null || role is null
            ? UserErrors.NotFound
            : new UserResponse(userId, email, role);
    }
}
