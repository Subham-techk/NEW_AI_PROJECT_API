using Application_Layer.Common;
using Application_Layer.Users.DTOs;
using Application_Layer.Users.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers.Users;

/// <summary>Users of the caller's company. Admin only; other roles get 403 and the UI shows an empty list.</summary>
[Authorize(Policy = AppPolicies.TenantAdmin)]
[Route("api/users")]
public class UsersController : ApiControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _userService.GetAllAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveUserRequestDto request, CancellationToken ct) =>
        FromResult(await _userService.CreateAsync(request, ct), StatusCodes.Status201Created);

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] SaveUserRequestDto request, CancellationToken ct) =>
        FromResult(await _userService.UpdateAsync(id, request, ct));

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct) =>
        NoContentFromResult(await _userService.DeleteAsync(id, ct));

    /// <summary>
    /// Not called by the UI yet. The Users screen does not send a password, so a user added there
    /// cannot sign in until an admin sets one here.
    /// </summary>
    [HttpPut("{id}/password")]
    public async Task<IActionResult> SetPassword(string id, [FromBody] SetPasswordRequestDto request, CancellationToken ct) =>
        NoContentFromResult(await _userService.SetPasswordAsync(id, request.Password, ct));
}
