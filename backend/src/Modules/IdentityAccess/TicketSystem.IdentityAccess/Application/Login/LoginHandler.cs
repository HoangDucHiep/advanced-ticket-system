using TicketSystem.IdentityAccess.Application.Abstractions;
using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Application.Login;

/// <summary>
/// Logs a user in. A malformed email, an unknown email and a wrong password all end in the same
/// <see cref="UserErrors.InvalidCredentials"/>, and the password is verified even when the user is missing.
/// </summary>
internal sealed class LoginHandler(
    IUnitOfWork unitOfWork,
    IUserRepository userRepository,
    ICredentialHasher credentialHasher,
    IAccessTokenIssuer accessTokenIssuer)
    : ICommandHandler<LoginCommand, LoginResponse>
{
    public async Task<Result<LoginResponse>> HandleAsync(LoginCommand command, CancellationToken ct)
    {
        var email = Email.Create(command.Email);
        if (email.IsFailure)
        {
            return UserErrors.InvalidCredentials;
        }

        // Nothing is written, so there is no commit: disposing the unit of work rolls the read-only transaction back.
        await unitOfWork.BeginAsync(ct);

        var user = await userRepository.GetByEmailAsync(email.Value, ct);
        var passwordMatches = credentialHasher.Verify(user?.PasswordHash, command.Password);
        if (user is null || !passwordMatches)
        {
            return UserErrors.InvalidCredentials;
        }

        var token = accessTokenIssuer.Issue(user.Id);
        return new LoginResponse(token.Value, token.ExpiresAt);
    }
}
