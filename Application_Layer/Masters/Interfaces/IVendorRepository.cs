using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>
/// Database work for vendor records. Every method is limited to the caller's own company
/// by the tenant filter in AppDbContext, so no method takes a company id.
/// </summary>
public interface IVendorRepository
{
    /// <summary>All records, newest first.</summary>
    Task<List<Vendor>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(string id, CancellationToken ct = default);

    /// <summary>True when another record of the company already has this vendor code.</summary>
    Task<bool> CodeExistsAsync(string code, string exceptId, CancellationToken ct = default);

    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    string? PrepareForSave(Vendor vendor);

    Task<SaveResult> AddAsync(Vendor vendor, CancellationToken ct = default);

    /// <summary>Writes every column of the record over the stored one.</summary>
    Task<SaveResult> UpdateAsync(Vendor vendor, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}
