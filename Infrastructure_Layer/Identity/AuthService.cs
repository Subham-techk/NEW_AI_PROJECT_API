using Application_Layer.Auth.DTOs;
using Application_Layer.Auth.Interfaces;
using Application_Layer.Common;
using Business_Layer.Tenancy;
using Infrastructure_Layer.Company;
using Infrastructure_Layer.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DriverRecord = Business_Layer.Erp.Driver;

namespace Infrastructure_Layer.Identity;

public class AuthService : IAuthService
{
    private const string InvalidLogin = "Incorrect email or password.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUser _currentUser;

    public AuthService(UserManager<ApplicationUser> userManager, AppDbContext db, IJwtTokenService jwtTokenService, ICurrentUser currentUser)
    {
        _userManager = userManager;
        _db = db;
        _jwtTokenService = jwtTokenService;
        _currentUser = currentUser;
    }

    public async Task<Result<AuthResponseDto>> RegisterAsync(RegisterRequestDto request, CancellationToken ct = default)
    {
        var email = request.Admin.Email.Trim();

        if (await _userManager.FindByEmailAsync(email) is not null)
            return Result.Conflict("This email is already registered. Sign in instead.");

        // Company, Head Office branch and first admin are created together or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var tenant = new Tenant { Code = await GenerateCompanyCodeAsync(request.Company.Name, ct) };
        CompanyService.Apply(request.Company, tenant);
        tenant.Email ??= email;

        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync(ct);

        var adminName = request.Admin.Name.Trim();
        var adminPhone = string.IsNullOrWhiteSpace(request.Admin.Phone) ? null : request.Admin.Phone.Trim();

        // Stored procedure: makes the Head Office branch from the company's own address.
        // (Nobody is logged in yet, so this insert cannot go through the tenant-stamping DbContext.)
        var branchPublicId = $"BRA-{Guid.NewGuid():N}";
        var branchId = (await _db.Database
            .SqlQuery<int>($"EXEC dbo.usp_Branch_CreateHeadOffice @TenantId = {tenant.TenantId}, @PublicId = {branchPublicId}, @Manager = {adminName}, @Phone = {adminPhone}")
            .ToListAsync(ct))
            .Single();

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = adminName,
            PhoneNumber = adminPhone,
            TenantId = tenant.TenantId,
            BranchId = branchId,
            RoleName = AppRoles.UiAdmin
        };

        var created = await _userManager.CreateAsync(admin, request.Admin.Password);
        if (!created.Succeeded)
            return Result.Invalid(Describe(created));

        var roleAdded = await _userManager.AddToRoleAsync(admin, AppRoles.TenantAdmin);
        if (!roleAdded.Succeeded)
            return Result.Invalid(Describe(roleAdded));

        await transaction.CommitAsync(ct);

        return Result.Ok(await SignInAsync(admin, new[] { AppRoles.TenantAdmin }, ct), "Company registered.");
    }

    public async Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return Result.Unauthorized(InvalidLogin);

        if (await _userManager.IsLockedOutAsync(user))
            return Result.Unauthorized("Too many failed attempts. Try again later.");

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);
            return Result.Unauthorized(InvalidLogin);
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        if (!user.IsActive)
            return Result.Unauthorized("Your account is deactivated. Contact your company administrator.");

        if (!await CompanyIsActiveAsync(user, ct))
            return Result.Unauthorized("Your company account is not active.");

        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        return Result.Ok(await SignInAsync(user, roles, ct), "Login successful.");
    }

    public async Task<Result<AuthUserDto>> GetCurrentAsync(CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _currentUser.UserId, ct);

        // 401 makes the UI drop the saved token and open the login page.
        if (user is null || !user.IsActive || !await CompanyIsActiveAsync(user, ct))
            return Result.Unauthorized("Your session is no longer valid. Please sign in again.");

        return Result.Ok(await ToUserAsync(user, await _userManager.GetRolesAsync(user), ct));
    }

    private async Task<bool> CompanyIsActiveAsync(ApplicationUser user, CancellationToken ct)
    {
        if (user.TenantId is not int tenantId)
            return true;

        return await _db.Tenants.AnyAsync(t => t.TenantId == tenantId && t.IsActive, ct);
    }

    private async Task<AuthResponseDto> SignInAsync(ApplicationUser user, IReadOnlyCollection<string> roles, CancellationToken ct)
    {
        var token = _jwtTokenService.GenerateToken(
            new TokenRequest(user.Id, user.Email!, user.FullName, user.TenantId, user.BranchId, RoleNameOf(user, roles), roles));

        return new AuthResponseDto { Token = token.Token, User = await ToUserAsync(user, roles, ct) };
    }

    private async Task<AuthUserDto> ToUserAsync(ApplicationUser user, IEnumerable<string> roles, CancellationToken ct)
    {
        var dto = new AuthUserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? "",
            Role = RoleNameOf(user, roles),
            CompanyId = user.TenantId?.ToString() ?? ""
        };

        // A driver's login is tied to their driver master record by mobile number.
        // The tenant filter is bypassed because at login no company is on the request yet.
        if (AppRoles.FromUi(dto.Role) == AppRoles.Driver &&user.TenantId is int tenantId && !string.IsNullOrEmpty(user.PhoneNumber))
        {
            dto.LinkedDriverId = await _db.Set<DriverRecord>()
                .IgnoreQueryFilters()
                .Where(d => d.TenantId == tenantId && d.Phone == user.PhoneNumber)
                .Select(d => d.Id)
                .FirstOrDefaultAsync(ct) ?? "";
        }

        return dto;
    }

    /// <summary>The role name the UI works with. Accounts from before role names were stored fall back to their Identity role.</summary>
    internal static string RoleNameOf(ApplicationUser user, IEnumerable<string> identityRoles) =>
        string.IsNullOrWhiteSpace(user.RoleName) ? AppRoles.ToUi(identityRoles) : user.RoleName;

    /// <summary>"Acme Transport Pvt Ltd" becomes "ACMETRAN", then "ACMETRAN2", "ACMETRAN3"... if already used.</summary>
    private async Task<string> GenerateCompanyCodeAsync(string companyName, CancellationToken ct)
    {
        var letters = new string(companyName.Where(c => c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9')).ToArray()).ToUpperInvariant();
        var baseCode = letters.Length >= 2 ? letters[..Math.Min(8, letters.Length)] : "COMPANY";

        var taken = await _db.Tenants
            .Where(t => t.Code.StartsWith(baseCode))
            .Select(t => t.Code)
            .ToListAsync(ct);

        var code = baseCode;
        for (var suffix = 2; taken.Contains(code, StringComparer.OrdinalIgnoreCase); suffix++)
            code = $"{baseCode}{suffix}";

        return code;
    }

    /// <summary>Identity's own messages (password rules etc.) in one line the UI can show as it is.</summary>
    internal static string Describe(IdentityResult result) => string.Join(" ", result.Errors.Select(e => e.Description));
}
