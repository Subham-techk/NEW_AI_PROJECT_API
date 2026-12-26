using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Business_Layer.Masters;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Masters;

/// <summary>
/// LINQ queries on the RateContracts table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class RateContractRepository : IRateContractRepository
{
    private readonly AppDbContext _db;

    public RateContractRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<RateContract>> GetAllAsync(CancellationToken ct = default) =>
        _db.RateContracts
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.RateContracts.AnyAsync(row => row.Id == id, ct);

    public Task<bool> ContractNoExistsAsync(string contractNo, string exceptId, CancellationToken ct = default) =>
        _db.RateContracts.AnyAsync(row => row.ContractNo == contractNo && row.Id != exceptId, ct);

    public string? PrepareForSave(RateContract rateContract) =>
        RecordRules.Clean(_db, rateContract);

    public async Task<SaveResult> AddAsync(RateContract rateContract, CancellationToken ct = default)
    {
        _db.RateContracts.Add(rateContract);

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

    public async Task<SaveResult> UpdateAsync(RateContract rateContract, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        rateContract.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.RateContracts.Update(rateContract);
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
        _db.RateContracts.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
