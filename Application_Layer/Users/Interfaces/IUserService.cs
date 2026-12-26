using Application_Layer.Common;
using Application_Layer.Users.DTOs;

namespace Application_Layer.Users.Interfaces;

/// <summary>User management, always scoped to the caller's own company.</summary>
public interface IUserService
{
    Task<Result<List<UserDto>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Adds a user. Without a password the user is on the staff list but cannot sign in yet.</summary>
    Task<Result<UserDto>> CreateAsync(SaveUserRequestDto request, CancellationToken ct = default);

    Task<Result<UserDto>> UpdateAsync(string userId, SaveUserRequestDto request, CancellationToken ct = default);

    Task<Result<bool>> DeleteAsync(string userId, CancellationToken ct = default);

    /// <summary>An admin sets (or resets) the sign-in password of a user of the same company.</summary>
    Task<Result<bool>> SetPasswordAsync(string userId, string password, CancellationToken ct = default);
}
