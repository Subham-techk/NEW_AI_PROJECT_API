using Application_Layer.Company;
using Business_Layer.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Persistence_Layer.Repositories.Company;

/// <summary>The company profile is the caller's own row in Tenants.</summary>
public class CompanyRepository : ICompanyRepository
{
    private readonly AppDbContext _db;

    public CompanyRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Tenant?> GetAsync(CancellationToken ct = default) =>
        _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.TenantId == _db.CurrentTenantId, ct);

    public Task<Tenant?> GetForUpdateAsync(CancellationToken ct = default) =>
        _db.Tenants.FirstOrDefaultAsync(t => t.TenantId == _db.CurrentTenantId, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        _db.SaveChangesAsync(ct);
}
