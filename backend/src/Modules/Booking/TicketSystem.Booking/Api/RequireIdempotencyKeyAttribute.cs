using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.Booking.Api;

/// <summary>
/// Refuses a request without a valid <c>Idempotency-Key</c> header: 1 to 64 characters of <c>[A-Za-z0-9_-]</c>
/// (api-contract, "Idempotency contract"). A resource filter, so it runs before model binding and the check of the
/// header comes before the check of the body. The key is only checked here; de-duplication is not built yet.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed partial class RequireIdempotencyKeyAttribute : Attribute, IResourceFilter
{
    private const string HeaderName = "Idempotency-Key";

    private static readonly Error Missing = new()
    {
        Code = "IDEMPOTENCY_KEY_REQUIRED",
        Title = "A valid Idempotency-Key header is required",
        Action = "Send an Idempotency-Key header of 1 to 64 characters from A-Z, a-z, 0-9, _ and -.",
        Type = ErrorType.Validation,
    };

    /// <inheritdoc />
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var values = context.HttpContext.Request.Headers[HeaderName];
        if (values.Count != 1 || values[0] is not { } key || !ValidKey().IsMatch(key))
        {
            context.Result = Missing.ToProblem(context.HttpContext);
        }
    }

    /// <inheritdoc />
    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,64}$")]
    private static partial Regex ValidKey();
}
