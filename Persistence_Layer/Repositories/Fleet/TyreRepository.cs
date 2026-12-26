using Application_Layer.Common;
using Application_Layer.Fleet.Interfaces;
using Business_Layer.Fleet;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Fleet;

/// <summary>
/// LINQ queries on the Tyres table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class TyreRepository : ITyreRepository
{
    private readonly AppDbContext _db;

    public TyreRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Tyre>> GetAllAsync(CancellationToken ct = default) =>
        _db.Tyres
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Tyres.AnyAsync(row => row.Id == id, ct);

    public Task<bool> SerialNoExistsAsync(string serialNo, string exceptId, CancellationToken ct = default) =>
        _db.Tyres.AnyAsync(row => row.SerialNo == serialNo && row.Id != exceptId, ct);

    public string? PrepareForSave(Tyre tyre) =>
        RecordRules.Clean(_db, tyre);

    public async Task<SaveResult> AddAsync(Tyre tyre, CancellationToken ct = default)
    {
        _db.Tyres.Add(tyre);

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

    public async Task<SaveResult> UpdateAsync(Tyre tyre, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        tyre.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Tyres.Update(tyre);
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
        _db.Tyres.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
