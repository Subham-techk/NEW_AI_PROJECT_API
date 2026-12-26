using Application_Layer.Common;
using Application_Layer.Company;
using Application_Layer.Erp;
using Business_Layer.Tenancy;
using Infrastructure_Layer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Company;

/// <summary>The company profile is the caller's own row in Tenants.</summary>
public class CompanyService : ICompanyService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IRoleAccess _access;

    public CompanyService(AppDbContext db, ICurrentUser currentUser, IRoleAccess access)
    {
        _access = access;
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<CompanyProfileDto>> GetAsync(CancellationToken ct = default)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == _currentUser.TenantId, ct);
        if (tenant is null)
            return Result.NotFound("Company not found.");

        return Result.Ok(ToDto(tenant));
    }

    public async Task<Result<CompanyProfileDto>> UpdateAsync(CompanyProfileDto profile, CancellationToken ct = default)
    {
        // Admin, or a role that has the Company Profile screen ticked.
        if (!await _access.CanOpenAsync(RolePermissions.CompanyScreen, ct))
            return Result.Forbidden("Your role is not allowed to change the company profile.");

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.TenantId == _currentUser.TenantId, ct);
        if (tenant is null)
            return Result.NotFound("Company not found.");

        Apply(profile, tenant);
        await _db.SaveChangesAsync(ct);

        return Result.Ok(ToDto(tenant), "Company profile saved.");
    }

    /// <summary>Copies the profile onto the company row. Also used when a company registers.</summary>
    public static void Apply(CompanyProfileDto profile, Tenant tenant)
    {
        tenant.Name = profile.Name.Trim();
        tenant.LegalName = Clean(profile.LegalName);
        tenant.BusinessType = Clean(profile.BusinessType);
        tenant.Email = Clean(profile.Email);
        tenant.Phone = Clean(profile.Phone);
        tenant.Website = Clean(profile.Website);
        tenant.GstNumber = Clean(profile.Gstin)?.ToUpperInvariant();
        tenant.PanNumber = Clean(profile.Pan)?.ToUpperInvariant();
        tenant.Cin = Clean(profile.Cin);
        tenant.TransporterId = Clean(profile.TransporterId);
        tenant.Address = Clean(profile.Address);
        tenant.City = Clean(profile.City);
        tenant.State = Clean(profile.State);
        tenant.Pincode = Clean(profile.Pincode);
        tenant.BankName = Clean(profile.BankName);
        tenant.AccountName = Clean(profile.AccountName);
        tenant.AccountNo = Clean(profile.AccountNo);
        tenant.Ifsc = Clean(profile.Ifsc)?.ToUpperInvariant();
        tenant.BankBranch = Clean(profile.BankBranch);
        tenant.GstMechanism = Clean(profile.GstMechanism);
        tenant.LrPrefix = Clean(profile.LrPrefix);
        tenant.TripPrefix = Clean(profile.TripPrefix);
        tenant.InvoicePrefix = Clean(profile.InvoicePrefix);
        tenant.AlertDays = profile.AlertDays;
        tenant.LrTerms = Clean(profile.LrTerms);
        tenant.InvoiceTerms = Clean(profile.InvoiceTerms);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CompanyProfileDto ToDto(Tenant t) => new()
    {
        Name = t.Name,
        LegalName = t.LegalName ?? "",
        BusinessType = t.BusinessType ?? "",
        Email = t.Email ?? "",
        Phone = t.Phone ?? "",
        Website = t.Website ?? "",
        Gstin = t.GstNumber ?? "",
        Pan = t.PanNumber ?? "",
        Cin = t.Cin ?? "",
        TransporterId = t.TransporterId ?? "",
        Address = t.Address ?? "",
        City = t.City ?? "",
        State = t.State ?? "",
        Pincode = t.Pincode ?? "",
        BankName = t.BankName ?? "",
        AccountName = t.AccountName ?? "",
        AccountNo = t.AccountNo ?? "",
        Ifsc = t.Ifsc ?? "",
        BankBranch = t.BankBranch ?? "",
        GstMechanism = t.GstMechanism ?? "",
        LrPrefix = t.LrPrefix ?? "",
        TripPrefix = t.TripPrefix ?? "",
        InvoicePrefix = t.InvoicePrefix ?? "",
        AlertDays = t.AlertDays,
        LrTerms = t.LrTerms ?? "",
        InvoiceTerms = t.InvoiceTerms ?? ""
    };
}
