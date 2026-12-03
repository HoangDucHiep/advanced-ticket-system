using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Shared.Infrastructure.Web;

public static class ResultProblemExtensions
{
    private const string TypeBaseUri = "https://errors.ticket.local/";

    public static int ToStatusCode(this ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        ErrorType.ProviderUnavailable => StatusCodes.Status502BadGateway,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "No HTTP status mapped for this error type."),
    };

    public static IActionResult ToProblem(this Error error, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(httpContext);

        var status = error.Type.ToStatusCode();
        var factory = httpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateProblemDetails(httpContext, status, error.Title);

        problem.Type = TypeFor(error.Code);
        problem.Extensions["code"] = error.Code;
        problem.Extensions["action"] = error.Action;

        if (error.Extensions is not null)
        {
            foreach (var (key, value) in error.Extensions)
            {
                problem.Extensions[key] = value;
            }
        }

        return new ObjectResult(problem) { StatusCode = status };
    }

    internal static string TypeFor(string code) =>
        TypeBaseUri + code.ToLowerInvariant().Replace('_', '-');
}
