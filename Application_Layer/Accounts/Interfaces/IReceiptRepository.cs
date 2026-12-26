using Application_Layer.Common;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Interfaces;

/// <summary>
/// Database work for receipt records. Every method is limited to the caller's own company
/// by the tenant filter in AppDbContext, so no method takes a company id.
/// </summary>
public interface IReceiptRepository
{
    /// <summary>All records, newest first.</summary>
    Task<List<Receipt>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(string id, CancellationToken ct = default);

    /// <summary>True when another record of the company already has this receipt number.</summary>
    Task<bool> ReceiptNoExistsAsync(string receiptNo, string exceptId, CancellationToken ct = default);

    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    string? PrepareForSave(Receipt receipt);

    Task<SaveResult> AddAsync(Receipt receipt, CancellationToken ct = default);

    /// <summary>Writes every column of the record over the stored one.</summary>
    Task<SaveResult> UpdateAsync(Receipt receipt, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}
