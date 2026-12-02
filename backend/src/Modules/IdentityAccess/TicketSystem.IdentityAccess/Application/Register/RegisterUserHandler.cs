using TicketSystem.IdentityAccess.Application.Abstractions;
using TicketSystem.IdentityAccess.Domain.Users;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Events;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.IdentityAccess.Application.Register;

/// <summary>
/// Registers a user following the step table of B7. The existence check gives a clean <c>EMAIL_TAKEN</c> in the usual
/// case; the unique index, translated by the repository, is what holds when two registrations race (B2).
/// </summary>
internal sealed class RegisterUserHandler(
    IUnitOfWork unitOfWork,
    IUserRepository userRepository,
    ICredentialHasher credentialHasher,
    IEventPublisher eventsPublisher,
    TimeProvider timeProvider)
    : ICommandHandler<RegisterUserCommand, UserResponse>
{
    public async Task<Result<UserResponse>> HandleAsync(RegisterUserCommand command, CancellationToken ct)
    {
        var email = Email.Create(command.Email);
        if (email.IsFailure)
        {
            return email.Error;
        }

        await unitOfWork.BeginAsync(ct);

        if (await userRepository.EmailExistsAsync(email.Value, ct))
        {
            return UserErrors.EmailTaken;
        }


        var user = User.Register(email.Value, credentialHasher.Hash(command.Password), timeProvider.GetUtcNow());
        userRepository.Add(user);

        var saved = await userRepository.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        foreach (var domainEvent in user.DequeueDomainEvents())
        {
            await eventsPublisher.PublishAsync(domainEvent, ct);
        }

        await unitOfWork.CommitAsync(ct);
        return new UserResponse(user.Id.Value, user.Email.Value, user.Role.ToString());
    }
}
