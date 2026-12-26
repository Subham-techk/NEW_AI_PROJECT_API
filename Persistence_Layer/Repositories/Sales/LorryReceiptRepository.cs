using Application_Layer.Common;
using Application_Layer.Sales.Interfaces;
using Business_Layer.Sales;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Sales;

/// <summary>
/// LINQ queries on the LorryReceipts table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class LorryReceiptRepository : ILorryReceiptRepository
{
    private readonly AppDbContext _db;

    public LorryReceiptRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<LorryReceipt>> GetAllAsync(CancellationToken ct = default) =>
        _db.LorryReceipts
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.LorryReceipts.AnyAsync(row => row.Id == id, ct);

    public Task<bool> LrNoExistsAsync(string lrNo, string exceptId, CancellationToken ct = default) =>
        _db.LorryReceipts.AnyAsync(row => row.LrNo == lrNo && row.Id != exceptId, ct);

    public string? PrepareForSave(LorryReceipt lorryReceipt) =>
        RecordRules.Clean(_db, lorryReceipt);

    public async Task<SaveResult> AddAsync(LorryReceipt lorryReceipt, CancellationToken ct = default)
    {
        _db.LorryReceipts.Add(lorryReceipt);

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

    public async Task<SaveResult> UpdateAsync(LorryReceipt lorryReceipt, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        lorryReceipt.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.LorryReceipts.Update(lorryReceipt);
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
        _db.LorryReceipts.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
