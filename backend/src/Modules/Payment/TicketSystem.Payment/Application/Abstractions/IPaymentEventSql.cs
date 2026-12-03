namespace TicketSystem.Payment.Application.Abstractions;

/// <summary>
/// Port for the hand-written SQL on <c>payment.payment_events</c> (D7, B8): the append-only record of every
/// notification, whose unique <c>stripe_event_id</c> makes a notification run once (BR-17).
/// </summary>
internal interface IPaymentEventSql
{
    /// <summary>
    /// Records the notification. Returns <c>false</c> when an event with this id was already recorded, and then
    /// changes nothing. The event is linked to <see cref="WebhookEvent.IntentId"/> only when that intent exists.
    /// </summary>
    Task<bool> TryRecordAsync(WebhookEvent webhookEvent, CancellationToken ct);
}
