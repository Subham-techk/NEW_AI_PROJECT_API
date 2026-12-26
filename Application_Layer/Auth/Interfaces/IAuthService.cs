using Application_Layer.Auth.DTOs;
using Application_Layer.Common;

namespace Application_Layer.Auth.Interfaces;

public interface IAuthService
{
    /// <summary>Creates the company, its first admin and a Head Office branch, and signs the admin in.</summary>
    Task<Result<AuthResponseDto>> RegisterAsync(RegisterRequestDto request, CancellationToken ct = default);

    Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default);

    /// <summary>The user of the current token. Used by the UI to restore the session after a page refresh.</summary>
    Task<Result<AuthUserDto>> GetCurrentAsync(CancellationToken ct = default);
}
