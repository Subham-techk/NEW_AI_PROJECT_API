using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Business_Layer.Accounts;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Accounts;

/// <summary>
/// LINQ queries on the Invoices table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _db;

    public InvoiceRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<FreightInvoice>> GetAllAsync(CancellationToken ct = default) =>
        _db.Invoices
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Invoices.AnyAsync(row => row.Id == id, ct);

    public Task<bool> InvoiceNoExistsAsync(string invoiceNo, string exceptId, CancellationToken ct = default) =>
        _db.Invoices.AnyAsync(row => row.InvoiceNo == invoiceNo && row.Id != exceptId, ct);

    public string? PrepareForSave(FreightInvoice invoice) =>
        RecordRules.Clean(_db, invoice);

    public async Task<SaveResult> AddAsync(FreightInvoice invoice, CancellationToken ct = default)
    {
        _db.Invoices.Add(invoice);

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

    public async Task<SaveResult> UpdateAsync(FreightInvoice invoice, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        invoice.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Invoices.Update(invoice);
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
        _db.Invoices.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
