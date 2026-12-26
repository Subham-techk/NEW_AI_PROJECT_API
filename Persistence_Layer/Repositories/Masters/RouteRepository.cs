using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Business_Layer.Masters;
using Microsoft.EntityFrameworkCore;
using Persistence_Layer.Configurations;
using Persistence_Layer.Repositories.Common;

namespace Persistence_Layer.Repositories.Masters;

/// <summary>
/// LINQ queries on the Routes table.
/// The company is never written here on purpose: AppDbContext adds "WHERE TenantId = caller's company"
/// to every query and stamps the company on every new record.
/// </summary>
public class RouteRepository : IRouteRepository
{
    private readonly AppDbContext _db;

    public RouteRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<RouteMaster>> GetAllAsync(CancellationToken ct = default) =>
        _db.Routes
            .AsNoTracking()
            .OrderByDescending(row => EF.Property<DateTime>(row, ErpModel.CreatedDate))
            .ThenBy(row => row.Id)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string id, CancellationToken ct = default) =>
        _db.Routes.AnyAsync(row => row.Id == id, ct);

    public string? PrepareForSave(RouteMaster route) =>
        RecordRules.Clean(_db, route);

    public async Task<SaveResult> AddAsync(RouteMaster route, CancellationToken ct = default)
    {
        _db.Routes.Add(route);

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

    public async Task<SaveResult> UpdateAsync(RouteMaster route, CancellationToken ct = default)
    {
        if (_db.CurrentTenantId is not int tenantId)
            return SaveResult.NotFound;

        // The row is found by (TenantId, Id), so the company comes from the login, never from the request.
        route.TenantId = tenantId;

        // Every column is written. CreatedDate keeps its first value.
        var entry = _db.Routes.Update(route);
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
        _db.Routes.Where(row => row.Id == id).ExecuteDeleteAsync(ct);
}
