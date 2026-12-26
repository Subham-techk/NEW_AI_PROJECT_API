using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Business_Layer.Accounts;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Accounts;

/// <summary>
/// LINQ queries on the VendorPayments table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class VendorPaymentRepository : IVendorPaymentRepository
{
    private readonly AppDbContext _db;

    public VendorPaymentRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<VendorPayment>> GetAllAsync(CancellationToken ct = default) =>
        _db.VendorPayments
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.VendorPayments.AnyAsync(row => row.Id == id, ct);

    public Task<bool> PaymentNoExistsAsync(string paymentNo, string exceptId, CancellationToken ct = default) =>
        _db.VendorPayments.AnyAsync(row => row.PaymentNo == paymentNo && row.Id != exceptId, ct);

    public string? PrepareForSave(VendorPayment vendorPayment) =>
        RecordRules.Clean(_db, vendorPayment);

    public async Task<SaveResult> AddAsync(VendorPayment vendorPayment, CancellationToken ct = default)
    {
        _db.VendorPayments.Add(vendorPayment);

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

    public async Task<SaveResult> UpdateAsync(VendorPayment vendorPayment, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        vendorPayment.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.VendorPayments.Update(vendorPayment);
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
        _db.VendorPayments.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
