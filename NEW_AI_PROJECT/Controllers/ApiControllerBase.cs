using Application_Layer.Common;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Turns a service result into the standard ApiResponse with the matching HTTP status.</summary>
    protected IActionResult FromResult<T>(Result<T> result, int successStatusCode = StatusCodes.Status200OK)
    {
        if (result.IsSuccess)
            return StatusCode(successStatusCode, ApiResponse.Ok(result.Value, result.Message, successStatusCode));

        var statusCode = result.Status switch
        {
            ResultStatus.NotFound => StatusCodes.Status404NotFound,
            ResultStatus.Conflict => StatusCodes.Status409Conflict,
            ResultStatus.Unauthorized => StatusCodes.Status401Unauthorized,
            ResultStatus.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest
        };

        return StatusCode(statusCode, ApiResponse.Fail(result.Message, statusCode, result.Errors));
    }
}
