using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Business_Layer.Accounts;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Accounts;

/// <summary>
/// LINQ queries on the Vouchers table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class VoucherRepository : IVoucherRepository
{
    private readonly AppDbContext _db;

    public VoucherRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Voucher>> GetAllAsync(CancellationToken ct = default) =>
        _db.Vouchers
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Vouchers.AnyAsync(row => row.Id == id, ct);

    public Task<bool> VoucherNoExistsAsync(string voucherNo, string exceptId, CancellationToken ct = default) =>
        _db.Vouchers.AnyAsync(row => row.VoucherNo == voucherNo && row.Id != exceptId, ct);

    public string? PrepareForSave(Voucher voucher) =>
        RecordRules.Clean(_db, voucher);

    public async Task<SaveResult> AddAsync(Voucher voucher, CancellationToken ct = default)
    {
        _db.Vouchers.Add(voucher);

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

    public async Task<SaveResult> UpdateAsync(Voucher voucher, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        voucher.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Vouchers.Update(voucher);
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
        _db.Vouchers.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
