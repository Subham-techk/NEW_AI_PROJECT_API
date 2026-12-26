using Application_Layer.Common;
using Application_Layer.Security.Interfaces;
using Business_Layer.Security;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Security;

/// <summary>
/// LINQ queries on the TenantRoles table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class RoleRepository : IRoleRepository
{
    private readonly AppDbContext _db;

    public RoleRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<TenantRole>> GetAllAsync(CancellationToken ct = default) =>
        _db.TenantRoles
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.TenantRoles.AnyAsync(row => row.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, string exceptId, CancellationToken ct = default) =>
        _db.TenantRoles.AnyAsync(row => row.Name == name && row.Id != exceptId, ct);

    public Task<TenantRole?> GetByNameAsync(string name, CancellationToken ct = default) =>
        _db.TenantRoles.AsNoTracking().FirstOrDefaultAsync(row => row.Name == name, ct);

    public string? PrepareForSave(TenantRole role) =>
        RecordRules.Clean(_db, role);

    public async Task<SaveResult> AddAsync(TenantRole role, CancellationToken ct = default)
    {
        _db.TenantRoles.Add(role);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (RecordRules.IsDuplicateKey(ex))
        {
            return SaveResult.Duplicate;
        }

        return SaveResult.Saved;
    }

    public async Task<SaveResult> UpdateAsync(TenantRole role, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        role.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.TenantRoles.Update(role);
        entry.Property(ErpModel.CreatedDate).IsModified = false;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // No row was updated: the record is not there, or it belongs to another company.
            return SaveResult.NotFound;
        }
        catch (DbUpdateException ex) when (RecordRules.IsDuplicateKey(ex))
        {
            return SaveResult.Duplicate;
        }

        return SaveResult.Saved;
    }

    public Task DeleteAsync(string id, CancellationToken ct = default) =>
        _db.TenantRoles.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
