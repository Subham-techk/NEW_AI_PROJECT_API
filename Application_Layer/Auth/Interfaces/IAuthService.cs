using Application_Layer.Auth.DTOs;
using Application_Layer.Common;

namespace Application_Layer.Auth.Interfaces;

public interface IAuthService
{
    Task<Result<RegisterCompanyResponseDto>> RegisterCompanyAsync(RegisterCompanyRequestDto request, CancellationToken ct = default);

    Task<Result<LoginResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default);
}
