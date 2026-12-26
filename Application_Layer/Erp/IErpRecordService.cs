using Application_Layer.Common;
using Business_Layer.Erp;

namespace Application_Layer.Erp;

/// <summary>
/// The four endpoints every data resource has: list, create, replace, delete.
/// Always limited to the caller's company and to what the caller's role allows (see <see cref="ErpResources"/>).
/// </summary>
public interface IErpRecordService<T> where T : ErpRecord
{
    Task<Result<List<T>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Stores a new record under the id the UI made. 409 when the id or its document number already exists.</summary>
    Task<Result<T>> CreateAsync(T record, CancellationToken ct = default);

    /// <summary>Replaces the whole record, including its nested lists.</summary>
    Task<Result<T>> UpdateAsync(string id, T record, CancellationToken ct = default);

    /// <summary>Deletes the record. 409 when other records still refer to it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}

/// <summary>Finds out whether a record is still referred to by other records, so it cannot be deleted.</summary>
public interface IRecordUsage
{
    /// <summary>Reason the record cannot be deleted, or null when nothing refers to it.</summary>
    Task<string?> GetAsync(string resourcePath, string id, CancellationToken ct = default);
}

public static class RecordId
{
    public const int MaxLength = 50;

    /// <summary>Ids are made by the UI and travel in URLs, so only letters, digits, '-', '_' and '.' are accepted.</summary>
    public static bool IsValid(string? id) =>
        !string.IsNullOrEmpty(id)
        && id.Length <= MaxLength
        && id.All(c => c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-' or '_' or '.');

    public const string InvalidMessage = "Record id is missing or not valid. It may contain letters, digits, '-', '_' and '.' (at most 50 characters).";
}
