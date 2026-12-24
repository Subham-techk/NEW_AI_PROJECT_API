using Application_Layer.Auth.DTOs;
using Application_Layer.Auth.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace NEW_AI_PROJECT.Controllers;

[AllowAnonymous]
[EnableRateLimiting("auth")]
[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Sign up a new company and its first administrator.</summary>
    [HttpPost("register-company")]
    public async Task<IActionResult> RegisterCompany([FromBody] RegisterCompanyRequestDto request, CancellationToken ct) =>
        FromResult(await _authService.RegisterCompanyAsync(request, ct), StatusCodes.Status201Created);

    /// <summary>Log in with email and password. The returned token carries the user's company.</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct) =>
        FromResult(await _authService.LoginAsync(request, ct));
}
