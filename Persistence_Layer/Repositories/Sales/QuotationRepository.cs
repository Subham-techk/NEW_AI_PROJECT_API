using Application_Layer.Common;
using Application_Layer.Sales.Interfaces;
using Business_Layer.Sales;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Sales;

/// <summary>
/// LINQ queries on the Quotations table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class QuotationRepository : IQuotationRepository
{
    private readonly AppDbContext _db;

    public QuotationRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Quotation>> GetAllAsync(CancellationToken ct = default) =>
        _db.Quotations
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Quotations.AnyAsync(row => row.Id == id, ct);

    public Task<bool> QuoteNoExistsAsync(string quoteNo, string exceptId, CancellationToken ct = default) =>
        _db.Quotations.AnyAsync(row => row.QuoteNo == quoteNo && row.Id != exceptId, ct);

    public string? PrepareForSave(Quotation quotation) =>
        RecordRules.Clean(_db, quotation);

    public async Task<SaveResult> AddAsync(Quotation quotation, CancellationToken ct = default)
    {
        _db.Quotations.Add(quotation);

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

    public async Task<SaveResult> UpdateAsync(Quotation quotation, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        quotation.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Quotations.Update(quotation);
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
        _db.Quotations.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
