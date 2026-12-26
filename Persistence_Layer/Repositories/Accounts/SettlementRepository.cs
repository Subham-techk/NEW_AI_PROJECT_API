using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Business_Layer.Accounts;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Accounts;

/// <summary>
/// LINQ queries on the Settlements table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class SettlementRepository : ISettlementRepository
{
    private readonly AppDbContext _db;

    public SettlementRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Settlement>> GetAllAsync(CancellationToken ct = default) =>
        _db.Settlements
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Settlements.AnyAsync(row => row.Id == id, ct);

    public Task<bool> SettlementNoExistsAsync(string settlementNo, string exceptId, CancellationToken ct = default) =>
        _db.Settlements.AnyAsync(row => row.SettlementNo == settlementNo && row.Id != exceptId, ct);

    public string? PrepareForSave(Settlement settlement) =>
        RecordRules.Clean(_db, settlement);

    public async Task<SaveResult> AddAsync(Settlement settlement, CancellationToken ct = default)
    {
        _db.Settlements.Add(settlement);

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

    public async Task<SaveResult> UpdateAsync(Settlement settlement, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        settlement.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Settlements.Update(settlement);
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
        _db.Settlements.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
