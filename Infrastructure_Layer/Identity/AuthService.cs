using Application_Layer.Auth.DTOs;
using Application_Layer.Auth.Interfaces;
using Application_Layer.Common;
using Business_Layer.Tenancy;
using Infrastructure_Layer.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Identity;

public class AuthService : IAuthService
{
    private const string InvalidLogin = "Invalid email or password.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(UserManager<ApplicationUser> userManager, AppDbContext db, IJwtTokenService jwtTokenService)
    {
        _userManager = userManager;
        _db = db;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<Result<RegisterCompanyResponseDto>> RegisterCompanyAsync(RegisterCompanyRequestDto request, CancellationToken ct = default)
    {
        var email = request.Email.Trim();

        string code;
        if (string.IsNullOrWhiteSpace(request.CompanyCode))
        {
            code = await GenerateCompanyCodeAsync(request.CompanyName, ct);
        }
        else
        {
            code = request.CompanyCode.Trim().ToUpperInvariant();
            if (await _db.Tenants.AnyAsync(t => t.Code == code, ct))
                return Result.Conflict($"Company code '{code}' is already taken.");
        }

        if (await _userManager.FindByEmailAsync(email) is not null)
            return Result.Conflict("This admin email is already registered. Sign in instead.");

        // Company and its first admin are created together or not at all.
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        var tenant = new Tenant
        {
            Name = request.CompanyName.Trim(),
            Code = code,
            BusinessType = Clean(request.BusinessType),
            Email = Clean(request.CompanyEmail) ?? email,
            Phone = Clean(request.Mobile),
            GstNumber = Clean(request.GstNumber)?.ToUpperInvariant(),
            PanNumber = Clean(request.PanNumber)?.ToUpperInvariant(),
            Address = Clean(request.Address),
            Country = Clean(request.Country),
            State = Clean(request.State),
            City = Clean(request.City),
            Pincode = Clean(request.Pincode)
        };

        _db.Tenants.Add(tenant);
        await _db.SaveChangesAsync(ct);

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.AdminFullName.Trim(),
            TenantId = tenant.TenantId
        };

        var created = await _userManager.CreateAsync(admin, request.Password);
        if (!created.Succeeded)
            return Result.Invalid("Registration failed.", created.Errors.Select(e => e.Description).ToList());

        var roleAdded = await _userManager.AddToRoleAsync(admin, AppRoles.TenantAdmin);
        if (!roleAdded.Succeeded)
            return Result.Invalid("Registration failed.", roleAdded.Errors.Select(e => e.Description).ToList());

        await transaction.CommitAsync(ct);

        return Result.Ok(new RegisterCompanyResponseDto
        {
            TenantId = tenant.TenantId,
            CompanyName = tenant.Name,
            CompanyCode = tenant.Code,
            AdminUserId = admin.Id,
            AdminEmail = email
        }, "Company registered. You can now log in.");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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

    public async Task<Result<LoginResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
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

        Tenant? tenant = null;
        if (user.TenantId is int tenantId)
        {
            tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == tenantId, ct);
            if (tenant is null || !tenant.IsActive)
                return Result.Unauthorized("Your company account is not active.");
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        var token = _jwtTokenService.GenerateToken(
            new TokenRequest(user.Id, user.Email!, user.FullName, user.TenantId, user.BranchId, roles));

        return Result.Ok(new LoginResponseDto
        {
            Token = token.Token,
            ExpiresAt = token.ExpiresAt,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email!,
            TenantId = user.TenantId,
            TenantName = tenant?.Name,
            BranchId = user.BranchId,
            Roles = roles
        }, "Login successful.");
    }
}
