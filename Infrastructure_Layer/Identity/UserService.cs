using Application_Layer.Common;
using Application_Layer.Security;
using Application_Layer.Users.DTOs;
using Application_Layer.Users.Interfaces;
using Business_Layer.Accounts;
using Business_Layer.Common;
using Business_Layer.Dispatch;
using Business_Layer.Fleet;
using Business_Layer.Masters;
using Business_Layer.Sales;
using Business_Layer.Security;
using Persistence_Layer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Identity;

namespace Infrastructure_Layer.Identity;

/// <summary>
/// User management on top of ASP.NET Identity. Identity's user table is not covered by the
/// automatic tenant filter (login must find a user before any company is known), so every
/// query here filters by the caller's company explicitly.
/// </summary>
public class UserService : IUserService
{
    private const string Active = "Active";
    private const string Inactive = "Inactive";
    private const string NoCompany = "No company on this login.";
    private const string RoleHelp = "Role not found. Use Admin, Dispatcher, Accountant, Driver or a role created on Roles & Permissions.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public UserService(UserManager<ApplicationUser> userManager, AppDbContext db, ICurrentUser currentUser)
    {
        _userManager = userManager;
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<List<UserDto>>> GetAllAsync(CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return Result.Forbidden(NoCompany);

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

        // BranchMaster is tenant-filtered: only this company's branches come back.
        var branchIds = await _db.BranchMaster.AsNoTracking().ToDictionaryAsync(b => b.BranchId, b => b.PublicId, ct);

        return Result.Ok(users
            .Select(u => ToDto(u, rolesByUser[u.Id], u.BranchId is int b ? branchIds.GetValueOrDefault(b) : null))
            .ToList());
    }

    public async Task<Result<UserDto>> CreateAsync(SaveUserRequestDto request, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return Result.Forbidden(NoCompany);

        if (!RecordId.IsValid(request.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        if (await ResolveRoleAsync(request.Role, ct) is not { } role)
            return Result.Invalid(RoleHelp);

        var branch = await FindBranchAsync(request.BranchId, ct);
        if (branch.NotFound)
            return Result.Invalid("Branch not found in your company.");

        // Identity's user id is unique across all companies.
        if (await _db.Users.AnyAsync(u => u.Id == request.Id, ct))
            return Result.Conflict("This user already exists.");

        var email = request.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return Result.Conflict("Another user already has this email.");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var user = new ApplicationUser
        {
            Id = request.Id,
            UserName = email,
            Email = email,
            FullName = request.Name.Trim(),
            PhoneNumber = Clean(request.Phone),
            TenantId = tenantId,
            BranchId = branch.BranchId,
            RoleName = role.Name,
            IsActive = IsActive(request.Status)
        };

        // Without a password the user is on the staff list but cannot sign in until an admin sets one.
        var created = string.IsNullOrEmpty(request.Password)
            ? await _userManager.CreateAsync(user)
            : await _userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return Result.Invalid(AuthService.Describe(created));

        var roleAdded = await _userManager.AddToRoleAsync(user, role.Identity);
        if (!roleAdded.Succeeded)
            return Result.Invalid(AuthService.Describe(roleAdded));

        await transaction.CommitAsync(ct);

        return Result.Ok(ToDto(user, new[] { role.Identity }, branch.PublicId), "User created.");
    }

    public async Task<Result<UserDto>> UpdateAsync(string userId, SaveUserRequestDto request, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return Result.Forbidden(NoCompany);

        if (!string.IsNullOrEmpty(request.Id) && request.Id != userId)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, ct);
        if (user is null)
            return Result.NotFound("User not found.");

        if (await ResolveRoleAsync(request.Role, ct) is not { } role)
            return Result.Invalid(RoleHelp);

        var isSelf = user.Id == _currentUser.UserId;
        if (isSelf && !IsActive(request.Status))
            return Result.Invalid("You cannot deactivate your own account.");
        if (isSelf && role.Identity != AppRoles.TenantAdmin)
            return Result.Invalid("You cannot remove your own Admin role.");

        var branch = await FindBranchAsync(request.BranchId, ct);
        if (branch.NotFound)
            return Result.Invalid("Branch not found in your company.");

        var email = request.Email.Trim();
        var emailChanged = !string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase);
        if (emailChanged && await _userManager.FindByEmailAsync(email) is not null)
            return Result.Conflict("Another user already has this email.");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        user.FullName = request.Name.Trim();
        user.PhoneNumber = Clean(request.Phone);
        user.BranchId = branch.BranchId;
        user.RoleName = role.Name;
        user.IsActive = IsActive(request.Status);

        if (emailChanged)
        {
            user.Email = email;
            user.UserName = email;
        }

        // UpdateAsync also refreshes the normalized email / user name and re-checks that they are unique.
        var updated = await _userManager.UpdateAsync(user);
        if (!updated.Succeeded)
            return Result.Invalid(AuthService.Describe(updated));

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count != 1 || currentRoles[0] != role.Identity)
        {
            var removed = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removed.Succeeded)
                return Result.Invalid(AuthService.Describe(removed));

            var added = await _userManager.AddToRoleAsync(user, role.Identity);
            if (!added.Succeeded)
                return Result.Invalid(AuthService.Describe(added));
        }

        if (!string.IsNullOrEmpty(request.Password))
        {
            var passwordSet = await ReplacePasswordAsync(user, request.Password);
            if (!passwordSet.Succeeded)
                return Result.Invalid(AuthService.Describe(passwordSet));
        }

        await transaction.CommitAsync(ct);

        return Result.Ok(ToDto(user, new[] { role.Identity }, branch.PublicId), "User updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string userId, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return Result.Forbidden(NoCompany);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, ct);
        if (user is null)
            return Result.NotFound("User not found.");

        if (user.Id == _currentUser.UserId)
            return Result.Invalid("You cannot delete your own account.");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        await _db.AlertReads.Where(a => a.UserId == userId).ExecuteDeleteAsync(ct);

        var deleted = await _userManager.DeleteAsync(user);
        if (!deleted.Succeeded)
            return Result.Invalid(AuthService.Describe(deleted));

        await transaction.CommitAsync(ct);

        return Result.Ok(true, "User deleted.");
    }

    public async Task<Result<bool>> SetPasswordAsync(string userId, string password, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return Result.Forbidden(NoCompany);

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.TenantId == tenantId, ct);
        if (user is null)
            return Result.NotFound("User not found.");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var result = await ReplacePasswordAsync(user, password);
        if (!result.Succeeded)
            return Result.Invalid(AuthService.Describe(result));

        await transaction.CommitAsync(ct);

        return Result.Ok(true, "Password set.");
    }

    private async Task<IdentityResult> ReplacePasswordAsync(ApplicationUser user, string password)
    {
        if (await _userManager.HasPasswordAsync(user))
        {
            var removed = await _userManager.RemovePasswordAsync(user);
            if (!removed.Succeeded)
                return removed;
        }

        return await _userManager.AddPasswordAsync(user, password);
    }

    /// <summary>Turns the branch id the UI sends into the internal key. An empty id means "no branch".</summary>
    private async Task<(bool NotFound, int? BranchId, string? PublicId)> FindBranchAsync(string? publicId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(publicId))
            return (false, null, null);

        // BranchMaster is tenant-filtered, so a branch of another company is simply "not found".
        var branchId = await _db.BranchMaster
            .Where(b => b.PublicId == publicId)
            .Select(b => (int?)b.BranchId)
            .FirstOrDefaultAsync(ct);

        return (branchId is null, branchId, publicId);
    }

    /// <summary>
    /// A standard role maps to its own Identity role. A role the company created (a row in TenantRoles, found by
    /// name) maps to the general "User" Identity role; its rights come from the menus ticked for it.
    /// </summary>
    private async Task<(string Identity, string Name)?> ResolveRoleAsync(string? uiRole, CancellationToken ct)
    {
        if (AppRoles.FromUi(uiRole) is { } standard)
            return (standard, AppRoles.ToUi(new[] { standard }));

        var name = uiRole?.Trim() ?? "";
        if (name.Length == 0)
            return null;

        // TenantRoles is tenant-filtered: only this company's roles are found.
        var saved = await _db.TenantRoles.Where(r => r.Name == name).Select(r => r.Name).FirstOrDefaultAsync(ct);

        return saved is null ? null : (AppRoles.User, saved);
    }

    private static bool IsActive(string? status) => !string.Equals(status?.Trim(), Inactive, StringComparison.OrdinalIgnoreCase);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static UserDto ToDto(ApplicationUser user, IEnumerable<string> roles, string? branchPublicId) => new()
    {
        Id = user.Id,
        Name = user.FullName,
        Email = user.Email ?? "",
        Phone = user.PhoneNumber ?? "",
        Role = AuthService.RoleNameOf(user, roles),
        BranchId = branchPublicId ?? "",
        Status = user.IsActive ? Active : Inactive
    };
}
