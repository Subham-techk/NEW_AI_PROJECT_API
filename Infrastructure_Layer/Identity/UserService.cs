using Application_Layer.Common;
using Application_Layer.Users.DTOs;
using Application_Layer.Users.Interfaces;
using Infrastructure_Layer.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Identity;

/// <summary>
/// User management on top of ASP.NET Identity. Identity's user table is not covered by the
/// automatic tenant filter (login must find a user before any company is known), so every
/// query here filters by the caller's company explicitly.
/// </summary>
public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public UserService(UserManager<ApplicationUser> userManager, AppDbContext db, ICurrentUser currentUser)
    {
        _userManager = userManager;
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<UserDto>> GetCurrentAsync(CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _currentUser.UserId, ct);
        if (user is null)
            return Result.NotFound("User not found.");

        return Result.Ok(ToDto(user, await _userManager.GetRolesAsync(user)));
    }

    public async Task<Result<List<UserDto>>> GetAllAsync(CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return Result.Forbidden("No company on this login.");

        var users = await _db.Users.AsNoTracking()
            .Where(u => u.TenantId == tenantId)
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

        var userIds = users.Select(u => u.Id).ToList();

        var roles = await (
            from userRole in _db.UserRoles
            join role in _db.Roles on userRole.RoleId equals role.Id
            where userIds.Contains(userRole.UserId)
            select new { userRole.UserId, role.Name }).ToListAsync(ct);

        var rolesByUser = roles.ToLookup(r => r.UserId, r => r.Name!);

        return Result.Ok(users.Select(u => ToDto(u, rolesByUser[u.Id].ToList())).ToList());
    }

    public async Task<Result<UserDto>> CreateAsync(CreateUserRequestDto request, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return Result.Forbidden("No company on this login.");

        var role = AppRoles.All.FirstOrDefault(r => string.Equals(r, request.Role?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (role is null)
            return Result.Invalid($"Role must be one of: {string.Join(", ", AppRoles.All)}.");

        // BranchMaster is tenant-filtered, so a branch of another company is simply "not found".
        if (request.BranchId is int branchId && !await _db.BranchMaster.AnyAsync(b => b.BranchId == branchId, ct))
            return Result.Invalid("Branch not found in your company.");

        var email = request.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return Result.Conflict("This email is already registered.");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.Mobile) ? null : request.Mobile.Trim(),
            TenantId = tenantId,
            BranchId = request.BranchId
        };

        var created = await _userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return Result.Invalid("User could not be created.", created.Errors.Select(e => e.Description).ToList());

        var roleAdded = await _userManager.AddToRoleAsync(user, role);
        if (!roleAdded.Succeeded)
            return Result.Invalid("User could not be created.", roleAdded.Errors.Select(e => e.Description).ToList());

        await transaction.CommitAsync(ct);

        return Result.Ok(ToDto(user, new[] { role }), "User created.");
    }

    public async Task<Result<UserDto>> SetActiveAsync(string userId, bool isActive, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return Result.Forbidden("No company on this login.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, ct);
        if (user is null)
            return Result.NotFound("User not found.");

        if (!isActive && user.Id == _currentUser.UserId)
            return Result.Invalid("You cannot deactivate your own account.");

        user.IsActive = isActive;
        await _db.SaveChangesAsync(ct);

        return Result.Ok(ToDto(user, await _userManager.GetRolesAsync(user)), isActive ? "User activated." : "User deactivated.");
    }

    private static UserDto ToDto(ApplicationUser user, IEnumerable<string> roles) => new()
    {
        UserId = user.Id,
        FullName = user.FullName,
        Email = user.Email ?? string.Empty,
        Mobile = user.PhoneNumber,
        TenantId = user.TenantId,
        BranchId = user.BranchId,
        IsActive = user.IsActive,
        CreatedDate = user.CreatedDate,
        Roles = roles.ToList()
    };
}
