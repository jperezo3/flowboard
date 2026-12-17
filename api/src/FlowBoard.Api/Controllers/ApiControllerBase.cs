using FlowBoard.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FlowBoard.Api.Controllers;

[ApiController]
[Authorize]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid UserId =>
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id)
            ? id
            : throw new InvalidOperationException("The token has no valid 'sub' claim.");

    protected IActionResult ToActionResult<T>(Result<T> result, int successStatus = StatusCodes.Status200OK) =>
        result.IsSuccess ? StatusCode(successStatus, result.Value) : FromError(result.Error!);

    protected IActionResult ToActionResult(Result result) =>
        result.IsSuccess ? NoContent() : FromError(result.Error!);

    /// <summary>Maps an expected error to ProblemDetails (RFC 9457).</summary>
    protected IActionResult FromError(Error error)
    {
        if (error.Type == ErrorType.Validation)
        {
            var validation = new ValidationProblemDetails(
                error.Details?.ToDictionary(kv => kv.Key, kv => kv.Value) ?? [])
            {
                Title = error.Message,
                Status = StatusCodes.Status400BadRequest,
            };
            validation.Extensions["code"] = error.Code;
            if (error.Details is null)
            {
                validation.Detail = error.Message;
            }

            return BadRequest(validation);
        }

        var status = error.Type switch
        {
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };

        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, status, title: error.Message);
        problem.Extensions["code"] = error.Code;
        return new ObjectResult(problem) { StatusCode = status };
    }
}
