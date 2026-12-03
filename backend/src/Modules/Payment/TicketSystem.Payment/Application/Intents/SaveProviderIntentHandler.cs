using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Contracts;
using TicketSystem.Payment.Domain.Intents;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Application.Intents;

/// <summary>
/// Saves the provider ids of an intent in a unit of work of its own, after the call to the provider (ADR-0006: no
/// call to the provider inside a transaction). The caller runs it in a fresh DI scope, because a unit of work begins
/// only once per scope.
/// </summary>
internal sealed class SaveProviderIntentHandler(IUnitOfWork unitOfWork, IPaymentIntentSql intents)
    : ICommandHandler<SaveProviderIntentCommand, PaymentIntentDto>
{
    public async Task<Result<PaymentIntentDto>> HandleAsync(SaveProviderIntentCommand command, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var intent = await intents.SaveProviderIdsAsync(
            command.IntentId, command.ProviderIntentId, command.ClientSecret, ct);
        if (intent is null)
        {
            return PaymentErrors.IntentNotFound;
        }

        await unitOfWork.CommitAsync(ct);
        return intent;
    }
}
