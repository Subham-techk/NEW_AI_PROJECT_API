using Application_Layer.Common;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers;

/// <summary>
/// Responses follow the contract of the Angular TMS_UI (TMS_UI/docs/API.md):
/// success returns the data itself as JSON; failure returns the matching HTTP status with
/// <c>{ "message": "text for the user" }</c>, which the UI shows as it is.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult FromResult<T>(Result<T> result, int successStatusCode = StatusCodes.Status200OK)
    {
        if (result.IsSuccess)
            return StatusCode(successStatusCode, result.Value);

        return Failure(result);
    }

    /// <summary>For deletes and other actions with nothing to send back: 204 on success.</summary>
    protected IActionResult NoContentFromResult<T>(Result<T> result) =>
        result.IsSuccess ? NoContent() : Failure(result);

    private IActionResult Failure<T>(Result<T> result)
    {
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
