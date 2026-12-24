using Application_Layer.Common;
using Application_Layer.Tenancy.DTOs;
using Application_Layer.Users.DTOs;
using Application_Layer.Users.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NEW_AI_PROJECT.Controllers;

[Authorize]
[Route("api/users")]
public class UsersController : ApiControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>The logged-in user's own profile.</summary>
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) =>
        FromResult(await _userService.GetCurrentAsync(ct));

    /// <summary>All users of the caller's company.</summary>
    [HttpGet]
    [Authorize(Policy = AppPolicies.TenantAdmin)]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        FromResult(await _userService.GetAllAsync(ct));

    /// <summary>Add a user to the caller's company.</summary>
    [HttpPost]
    [Authorize(Policy = AppPolicies.TenantAdmin)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequestDto request, CancellationToken ct) =>
        FromResult(await _userService.CreateAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Activate or deactivate a user of the caller's company.</summary>
    [HttpPatch("{userId}/status")]
    [Authorize(Policy = AppPolicies.TenantAdmin)]
    public async Task<IActionResult> SetActive(string userId, [FromBody] SetActiveRequestDto request, CancellationToken ct) =>
        FromResult(await _userService.SetActiveAsync(userId, request.IsActive, ct));
}
