using Application_Layer.Common;
using Application_Layer.Dispatch.Interfaces;
using Business_Layer.Dispatch;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Dispatch;

/// <summary>
/// LINQ queries on the Trips table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class TripRepository : ITripRepository
{
    private readonly AppDbContext _db;

    public TripRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<Trip>> GetAllAsync(CancellationToken ct = default) =>
        _db.Trips
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Trips.AnyAsync(row => row.Id == id, ct);

    public Task<bool> TripNoExistsAsync(string tripNo, string exceptId, CancellationToken ct = default) =>
        _db.Trips.AnyAsync(row => row.TripNo == tripNo && row.Id != exceptId, ct);

    public string? PrepareForSave(Trip trip) =>
        RecordRules.Clean(_db, trip);

    public async Task<SaveResult> AddAsync(Trip trip, CancellationToken ct = default)
    {
        _db.Trips.Add(trip);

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

    public async Task<SaveResult> UpdateAsync(Trip trip, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        trip.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Trips.Update(trip);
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
        _db.Trips.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
