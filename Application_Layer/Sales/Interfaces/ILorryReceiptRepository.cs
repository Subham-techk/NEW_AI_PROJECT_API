using Application_Layer.Common;
using Business_Layer.Sales;

namespace Application_Layer.Sales.Interfaces;

/// <summary>
/// Database work for LR records. Every method is limited to the caller's own company
/// by the tenant filter in AppDbContext, so no method takes a company id.
/// </summary>
public interface ILorryReceiptRepository
{
    /// <summary>All records, newest first.</summary>
    Task<List<LorryReceipt>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(string id, CancellationToken ct = default);

    /// <summary>True when another record of the company already has this lr number.</summary>
    Task<bool> LrNoExistsAsync(string lrNo, string exceptId, CancellationToken ct = default);

    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    string? PrepareForSave(LorryReceipt lorryReceipt);

    Task<SaveResult> AddAsync(LorryReceipt lorryReceipt, CancellationToken ct = default);

    /// <summary>Writes every column of the record over the stored one.</summary>
    Task<SaveResult> UpdateAsync(LorryReceipt lorryReceipt, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}
