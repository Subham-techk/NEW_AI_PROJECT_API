using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Business_Layer.Masters;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Masters;

/// <summary>
/// LINQ queries on the Vendors table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class VendorRepository : IVendorRepository
{
    private readonly AppDbContext _db;

    public VendorRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Vendor>> GetAllAsync(CancellationToken ct = default) =>
        _db.Vendors
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Vendors.AnyAsync(row => row.Id == id, ct);

    public Task<bool> CodeExistsAsync(string code, string exceptId, CancellationToken ct = default) =>
        _db.Vendors.AnyAsync(row => row.Code == code && row.Id != exceptId, ct);

    public string? PrepareForSave(Vendor vendor) =>
        RecordRules.Clean(_db, vendor);

    public async Task<SaveResult> AddAsync(Vendor vendor, CancellationToken ct = default)
    {
        _db.Vendors.Add(vendor);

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

    public async Task<SaveResult> UpdateAsync(Vendor vendor, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        vendor.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Vendors.Update(vendor);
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
        _db.Vendors.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
