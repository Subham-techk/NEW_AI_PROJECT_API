using Application_Layer.Common;
using Business_Layer.Security;

namespace Application_Layer.Security.Interfaces;

/// <summary>
/// Database work for role records. Every method is limited to the caller's own company
/// by the tenant filter in AppDbContext, so no method takes a company id.
/// </summary>
public interface IRoleRepository
{
    /// <summary>All records, newest first.</summary>
    Task<List<TenantRole>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(string id, CancellationToken ct = default);

    /// <summary>True when another record of the company already has this role name.</summary>
    Task<bool> NameExistsAsync(string name, string exceptId, CancellationToken ct = default);

    /// <summary>The saved role with this name, or null. Used to find out what a user's role may open.</summary>
    Task<TenantRole?> GetByNameAsync(string name, CancellationToken ct = default);

    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    string? PrepareForSave(TenantRole role);

    Task<SaveResult> AddAsync(TenantRole role, CancellationToken ct = default);

    /// <summary>Writes every column of the record over the stored one.</summary>
    Task<SaveResult> UpdateAsync(TenantRole role, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}
