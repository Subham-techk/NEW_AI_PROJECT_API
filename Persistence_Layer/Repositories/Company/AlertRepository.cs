using System.Text.Json;
using Application_Layer.Company;
using Microsoft.EntityFrameworkCore;

namespace Persistence_Layer.Repositories.Company;

public class AlertRepository : IAlertRepository
{
    private readonly AppDbContext _db;

    public AlertRepository(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>LINQ: a plain filtered read.</summary>
    public Task<List<string>> GetReadAsync(string userId, CancellationToken ct = default) =>
        _db.AlertReads
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.AlertId)
            .Select(a => a.AlertId)
            .ToListAsync(ct);

    /// <summary>
    /// Stored procedure dbo.usp_AlertRead_Replace: the old rows are removed and the new ones added
    /// in one transaction on the server. The ids are passed as a JSON array.
    /// </summary>
    public Task<List<string>> ReplaceReadAsync(int tenantId, string userId, IReadOnlyCollection<string> alertIds, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(alertIds);

        return _db.Database
            .SqlQuery<string>($"EXEC dbo.usp_AlertRead_Replace @TenantId = {tenantId}, @UserId = {userId}, @AlertIds = {json}")
            .ToListAsync(ct);
    }
}
