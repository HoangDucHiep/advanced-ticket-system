using System.Text;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.Payment.Application.Webhooks;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Payment.Api;

/// <summary>
/// Where Stripe sends its notifications (FR-38, concurrency.md #7). Anonymous: the caller is Stripe, and what proves it is
/// the signature of the body, not a login. Route: <c>api/webhooks</c>.
/// </summary>
[Route("api/webhooks")]
[AllowAnonymous]
public sealed class StripeWebhookController(
    ICommandHandler<HandleStripeWebhookCommand, StripeWebhookResponse> handleWebhook) : ApiControllerBase
{
    /// <summary>
    /// Handles one notification: 200 when it was accepted (also when it was a repeat or needs no action), 400
    /// <c>INVALID_WEBHOOK_SIGNATURE</c> when the signature or the body is not valid, 500 when processing failed and
    /// everything was rolled back, so Stripe sends the event again.
    /// </summary>
    [HttpPost("stripe")]
    [ProducesResponseType<StripeWebhookResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        // The signature is computed over the exact bytes Stripe sent, so the body is read as text and never bound to a model.
        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync(ct);

        var signature = Request.Headers["Stripe-Signature"].ToString();
        var result = await handleWebhook.HandleAsync(new HandleStripeWebhookCommand(body, signature), ct);
        return FromResult(result, response => Ok(response));
    }
}
