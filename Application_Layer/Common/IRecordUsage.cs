namespace Application_Layer.Common;

/// <summary>Finds out whether a record is still referred to by other records, so it cannot be deleted.</summary>
public interface IRecordUsage
{
    /// <summary>Reason the record cannot be deleted, or null when nothing refers to it.</summary>
    Task<string?> GetAsync(string resourcePath, string id, CancellationToken ct = default);
}
