using System.Text.Json;
using Application_Layer.Common;
using Application_Layer.Erp;
using Business_Layer.Erp;
using Infrastructure_Layer.Persistence;
using Infrastructure_Layer.Persistence.Configurations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Erp;

/// <summary>
/// List / create / replace / delete for one kind of TMS record, written with LINQ on top of EF Core.
/// The company never appears in these queries: AppDbContext adds "WHERE TenantId = caller's company"
/// to every one of them and stamps it on every insert.
/// </summary>
public class ErpRecordService<T> : IErpRecordService<T> where T : ErpRecord
{
    private static readonly ErpResource Resource = ErpResources.Of<T>();

    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IRecordUsage _usage;
    private readonly IRoleAccess _access;

    public ErpRecordService(AppDbContext db, ICurrentUser currentUser, IRecordUsage usage, IRoleAccess access)
    {
        _access = access;
        _db = db;
        _currentUser = currentUser;
        _usage = usage;
    }

    public async Task<Result<List<T>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        // Newest first, the same order the UI keeps while the user is working.
        var records = await _db.Set<T>()
            .AsNoTracking()
            .OrderByDescending(e => EF.Property<DateTime>(e, ErpModel.CreatedDate))
            .ThenBy(e => e.Id)
            .ToListAsync(ct);

        return Result.Ok(records);
    }

    public async Task<Result<T>> CreateAsync(T record, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(record.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        if (Clean(record) is { } problem)
            return Result.Invalid(problem);

        if (await _db.Set<T>().AnyAsync(e => e.Id == record.Id, ct))
            return Result.Conflict($"This {Resource.Label.ToLowerInvariant()} already exists.");

        if (await NumberTakenAsync(record, ct))
            return Result.Conflict(NumberTakenMessage(record));

        _db.Set<T>().Add(record);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsDuplicateKey(ex))
        {
            // Two users saved the same number at the same moment; the unique index decided.
            return Result.Conflict(NumberTakenMessage(record));
        }

        return Result.Ok(record, $"{Resource.Label} created.");
    }

    public async Task<Result<T>> UpdateAsync(string id, T record, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (_currentUser.TenantId is not int tenantId)
            return NotAllowed();

        if (!string.IsNullOrEmpty(record.Id) && record.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        record.Id = id;
        record.TenantId = tenantId;

        if (Clean(record) is { } problem)
            return Result.Invalid(problem);

        if (await NumberTakenAsync(record, ct))
            return Result.Conflict(NumberTakenMessage(record));

        // The body is the whole record, so every column is written: UPDATE ... WHERE TenantId = @company AND Id = @id.
        var entry = _db.Set<T>().Update(record);
        entry.Property(ErpModel.CreatedDate).IsModified = false;

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // No row was updated: the record is not there (or belongs to another company).
            return NotFound();
        }
        catch (DbUpdateException ex) when (IsDuplicateKey(ex))
        {
            return Result.Conflict(NumberTakenMessage(record));
        }

        return Result.Ok(record, $"{Resource.Label} updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _db.Set<T>().AnyAsync(e => e.Id == id, ct))
            return NotFound();

        // Stored procedure: looks through every table that can refer to this record.
        var usage = await _usage.GetAsync(Resource.Path, id, ct);
        if (usage is not null)
            return Result.Conflict(usage);

        await _db.Set<T>().Where(e => e.Id == id).ExecuteDeleteAsync(ct);

        return Result.Ok(true, $"{Resource.Label} deleted.");
    }

    private static Failure NotAllowed() => Result.Forbidden($"Your role is not allowed to do this with {Resource.Path}.");

    private static Failure NotFound() => Result.NotFound($"{Resource.Label} not found.");

    /// <summary>
    /// Makes the record safe to store: missing text becomes "", missing lists become empty,
    /// and text longer than its column is refused with a message instead of a database error.
    /// </summary>
    private string? Clean(T record)
    {
        foreach (var property in _db.Model.FindEntityType(typeof(T))!.GetProperties())
        {
            var member = property.PropertyInfo;
            if (member is null || property.IsNullable)
                continue;

            var value = member.GetValue(record);

            if (property.ClrType == typeof(string))
            {
                if (value is null)
                    member.SetValue(record, "");
                else if (property.GetMaxLength() is int max && ((string)value).Length > max)
                    return $"'{JsonNamingPolicy.CamelCase.ConvertName(member.Name)}' is too long (at most {max} characters).";
            }
            else if (value is null && property.ClrType.IsClass)
            {
                member.SetValue(record, Activator.CreateInstance(property.ClrType));
            }
        }

        return null;
    }

    private static string NumberOf(T record) =>
        Resource.NumberProperty is { } name ? (string?)typeof(T).GetProperty(name)!.GetValue(record) ?? "" : "";

    private async Task<bool> NumberTakenAsync(T record, CancellationToken ct)
    {
        var number = NumberOf(record);
        if (number.Length == 0)
            return false;

        var column = Resource.NumberProperty!;
        return await _db.Set<T>().AnyAsync(e => EF.Property<string>(e, column) == number && e.Id != record.Id, ct);
    }

    private static string NumberTakenMessage(T record) =>
        NumberOf(record) is { Length: > 0 } number
            ? $"{Resource.NumberLabel} '{number}' is already used."
            : $"This {Resource.Label.ToLowerInvariant()} already exists.";

    /// <summary>SQL Server errors 2601 / 2627: a unique index or the primary key refused the row.</summary>
    private static bool IsDuplicateKey(DbUpdateException ex) => ex.InnerException is SqlException { Number: 2601 or 2627 };
}
