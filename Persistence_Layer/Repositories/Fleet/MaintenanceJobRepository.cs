using Application_Layer.Common;
using Application_Layer.Fleet.Interfaces;
using Business_Layer.Fleet;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Fleet;

/// <summary>
/// LINQ queries on the MaintenanceJobs table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class MaintenanceJobRepository : IMaintenanceJobRepository
{
    private readonly AppDbContext _db;

    public MaintenanceJobRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<MaintenanceJob>> GetAllAsync(CancellationToken ct = default) =>
        _db.MaintenanceJobs
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.MaintenanceJobs.AnyAsync(row => row.Id == id, ct);

    public Task<bool> JobNoExistsAsync(string jobNo, string exceptId, CancellationToken ct = default) =>
        _db.MaintenanceJobs.AnyAsync(row => row.JobNo == jobNo && row.Id != exceptId, ct);

    public string? PrepareForSave(MaintenanceJob maintenanceJob) =>
        RecordRules.Clean(_db, maintenanceJob);

    public async Task<SaveResult> AddAsync(MaintenanceJob maintenanceJob, CancellationToken ct = default)
    {
        _db.MaintenanceJobs.Add(maintenanceJob);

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

    public async Task<SaveResult> UpdateAsync(MaintenanceJob maintenanceJob, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        maintenanceJob.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.MaintenanceJobs.Update(maintenanceJob);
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
        _db.MaintenanceJobs.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
