using Microsoft.EntityFrameworkCore;

using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.IdentityAccess.Infrastructure;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Application.GetCurrentUser;

/// <summary>
/// Read side (B8): projects straight from the DbContext, no aggregate. The role comes from <see cref="ICurrentUser"/>,
/// the same answer the authorization policies get, never from the token.
/// </summary>
internal sealed class GetCurrentUserHandler(IUnitOfWork unitOfWork, IdentityDbContext db, ICurrentUser currentUser)
    : IQueryHandler<GetCurrentUserQuery, UserResponse>
{
    public async Task<Result<UserResponse>> HandleAsync(GetCurrentUserQuery query, CancellationToken ct)
    {
        if (currentUser.UserId is not { } userGuid)
        {
            return UserErrors.NotFound;
        }

        await unitOfWork.BeginAsync(ct);

        var id = UserId.From(userGuid);
        var email = await db.Users
            .AsNoTracking()
            .Where(user => user.Id == id)
            .Select(user => user.Email)
            .SingleOrDefaultAsync(ct);
        var role = await currentUser.GetRoleAsync(ct);

        return email is null || role is null
            ? UserErrors.NotFound
            : new UserResponse(userGuid, email.Value, role);
    }
}
