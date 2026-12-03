using TicketSystem.Payment.Contracts;
using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Payment.Application.Intents;

/// <summary>Reads one payment intent by id (the first step of connecting it to the provider).</summary>
internal sealed record GetIntentQuery(Guid IntentId) : IQuery<PaymentIntentDto>;
