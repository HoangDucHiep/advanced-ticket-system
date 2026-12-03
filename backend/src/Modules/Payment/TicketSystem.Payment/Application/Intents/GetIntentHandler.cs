using TicketSystem.Payment.Application.Abstractions;
using TicketSystem.Payment.Contracts;
using TicketSystem.Payment.Domain.Intents;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Abstractions.Persistence;
using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Payment.Application.Intents;

/// <summary>Read side (B8): one intent by id, in a short unit of work of its own.</summary>
internal sealed class GetIntentHandler(IUnitOfWork unitOfWork, IPaymentIntentSql intents)
    : IQueryHandler<GetIntentQuery, PaymentIntentDto>
{
    public async Task<Result<PaymentIntentDto>> HandleAsync(GetIntentQuery query, CancellationToken ct)
    {
        await unitOfWork.BeginAsync(ct);

        var intent = await intents.FindAsync(query.IntentId, ct);
        return intent is null ? PaymentErrors.IntentNotFound : intent;
    }
}
