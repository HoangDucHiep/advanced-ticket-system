using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.Shared.Abstractions.Results;

namespace TicketSystem.Shared.Infrastructure.Web;

[ApiController]
[Route("api/[controller]")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, ProblemContentType.Json)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, ProblemContentType.Json)]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult FromResult(Result result, Func<IActionResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);

        return result.IsSuccess ? onSuccess() : result.Error.ToProblem(HttpContext);
    }

    protected IActionResult FromResult<T>(Result<T> result, Func<T, IActionResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);

        return result.IsSuccess ? onSuccess(result.Value) : result.Error.ToProblem(HttpContext);
    }
}
