using Application_Layer.Auth.DTOs;
using Application_Layer.Auth.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace NEW_AI_PROJECT.Controllers.Auth;

[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Sign up a new company with its first administrator. The admin is signed in directly.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request, CancellationToken ct) =>
        FromResult(await _authService.RegisterAsync(request, ct));

    /// <summary>Log in with email and password. The returned token carries the user's company.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct) =>
        FromResult(await _authService.LoginAsync(request, ct));

    /// <summary>The user of the token. The UI calls this after a page refresh.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct) =>
        FromResult(await _authService.GetCurrentAsync(ct));
}
