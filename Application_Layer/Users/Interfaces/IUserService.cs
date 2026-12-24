using Application_Layer.Common;
using Application_Layer.Users.DTOs;

namespace Application_Layer.Users.Interfaces;

/// <summary>User management, always scoped to the caller's own company.</summary>
public interface IUserService
{
    Task<Result<UserDto>> GetCurrentAsync(CancellationToken ct = default);

    Task<Result<List<UserDto>>> GetAllAsync(CancellationToken ct = default);

    Task<Result<UserDto>> CreateAsync(CreateUserRequestDto request, CancellationToken ct = default);

    Task<Result<UserDto>> SetActiveAsync(string userId, bool isActive, CancellationToken ct = default);
}
