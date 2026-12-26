using Application_Layer.Common;
using Application_Layer.Erp;
using Infrastructure_Layer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Erp;

/// <summary>
/// Calls the stored procedure dbo.usp_Erp_RecordUsage (Database/Scripts/003_TmsErp.sql).
/// One call checks all the tables that can refer to a record, including ids kept inside JSON columns
/// (LR ids of a trip, invoice ids of a receipt), which is why this is a procedure and not LINQ.
/// </summary>
public class RecordUsage : IRecordUsage
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public RecordUsage(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<string?> GetAsync(string resourcePath, string id, CancellationToken ct = default)
    {
        if (_currentUser.TenantId is not int tenantId)
            return null;

        // The procedure returns one row with the reason, or no row when the record is not used.
        var reasons = await _db.Database
            .SqlQuery<string>($"EXEC dbo.usp_Erp_RecordUsage @TenantId = {tenantId}, @Resource = {resourcePath}, @Id = {id}")
            .ToListAsync(ct);

        return reasons.FirstOrDefault();
    }
}
