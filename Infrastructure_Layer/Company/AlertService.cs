using System.Text.Json;
using Application_Layer.Common;
using Application_Layer.Company;
using Infrastructure_Layer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Company;

public class AlertService : IAlertService
{
    private const int MaxAlertIdLength = 200;

    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public AlertService(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    /// <summary>LINQ: a plain filtered read.</summary>
    public async Task<Result<List<string>>> GetReadAsync(CancellationToken ct = default)
    {
        var userId = _currentUser.UserId;

        var ids = await _db.AlertReads.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderBy(a => a.AlertId)
            .Select(a => a.AlertId)
            .ToListAsync(ct);

        return Result.Ok(ids);
    }

    /// <summary>
    /// Stored procedure dbo.usp_AlertRead_Replace: the UI sends the full list every time, so the old rows
    /// are removed and the new ones added in one transaction on the server.
    /// </summary>
    public async Task<Result<List<string>>> ReplaceReadAsync(IReadOnlyCollection<string> alertIds, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId || _currentUser.UserId is not { } userId)
            return Result.Forbidden("No company on this login.");

        var clean = alertIds
            .Where(id => !string.IsNullOrWhiteSpace(id) && id.Length <= MaxAlertIdLength)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var json = JsonSerializer.Serialize(clean);

        var saved = await _db.Database
            .SqlQuery<string>($"EXEC dbo.usp_AlertRead_Replace @TenantId = {tenantId}, @UserId = {userId}, @AlertIds = {json}")
            .ToListAsync(ct);

        return Result.Ok(saved);
    }
}
