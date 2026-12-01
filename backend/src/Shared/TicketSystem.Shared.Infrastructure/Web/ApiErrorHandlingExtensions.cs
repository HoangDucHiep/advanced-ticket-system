using System.Diagnostics;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace TicketSystem.Shared.Infrastructure.Web;

public static class ApiErrorHandlingExtensions
{
    private const string ValidationFailedCode = "VALIDATION_FAILED";

    private static readonly Dictionary<int, (string Code, string Action)> FallbackByStatus = new()
    {
        [StatusCodes.Status400BadRequest] = ("BAD_REQUEST", "Fix the request and send it again."),
        [StatusCodes.Status401Unauthorized] = ("UNAUTHENTICATED", "Sign in, or refresh the access token, then retry."),
        [StatusCodes.Status403Forbidden] = ("FORBIDDEN", "Your role does not allow this action."),
        [StatusCodes.Status404NotFound] = ("NOT_FOUND", "Check the address and go back to the list."),
        [StatusCodes.Status405MethodNotAllowed] = ("METHOD_NOT_ALLOWED", "Use an HTTP method this endpoint supports."),
        [StatusCodes.Status415UnsupportedMediaType] = ("UNSUPPORTED_MEDIA_TYPE", "Send the body as application/json."),
        [StatusCodes.Status500InternalServerError] = (GlobalExceptionHandler.InternalErrorCode, "Try again later."),
    };

    public static IServiceCollection AddApiErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;

            problem.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;

            if (!problem.Extensions.ContainsKey("code")
                && FallbackByStatus.TryGetValue(problem.Status ?? context.HttpContext.Response.StatusCode, out var fallback))
            {
                problem.Type = ResultProblemExtensions.TypeFor(fallback.Code);
                problem.Extensions["code"] = fallback.Code;
                problem.Extensions["action"] = fallback.Action;
            }
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.Configure<ApiBehaviorOptions>(options => options.InvalidModelStateResponseFactory = context =>
        {
            var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
            var problem = factory.CreateValidationProblemDetails(
                context.HttpContext,
                context.ModelState,
                StatusCodes.Status400BadRequest,
                title: "The request has invalid fields.");

            problem.Type = ResultProblemExtensions.TypeFor(ValidationFailedCode);
            problem.Extensions["code"] = ValidationFailedCode;
            problem.Extensions["action"] = "Fix the fields listed in errors and send the request again.";

            return new BadRequestObjectResult(problem);
        });

        return services;
    }

    public static IApplicationBuilder UseApiErrorHandling(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }
}
