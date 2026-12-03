using TicketSystem.Payment.Contracts;
using TicketSystem.Shared.Abstractions.Application;

namespace TicketSystem.Payment.Application.Intents;

/// <summary>Stores the ids the payment provider gave for an intent.</summary>
internal sealed record SaveProviderIntentCommand(Guid IntentId, string ProviderIntentId, string ClientSecret)
    : ICommand<PaymentIntentDto>;
