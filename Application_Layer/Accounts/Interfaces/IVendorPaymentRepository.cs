using Application_Layer.Common;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Interfaces;

/// <summary>
/// Database work for transporter payment records. Every method is limited to the caller's own company
/// by the tenant filter in AppDbContext, so no method takes a company id.
/// </summary>
public interface IVendorPaymentRepository
{
    /// <summary>All records, newest first.</summary>
    Task<List<VendorPayment>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(string id, CancellationToken ct = default);

    /// <summary>True when another record of the company already has this payment number.</summary>
    Task<bool> PaymentNoExistsAsync(string paymentNo, string exceptId, CancellationToken ct = default);

    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    string? PrepareForSave(VendorPayment vendorPayment);

    Task<SaveResult> AddAsync(VendorPayment vendorPayment, CancellationToken ct = default);

    /// <summary>Writes every column of the record over the stored one.</summary>
    Task<SaveResult> UpdateAsync(VendorPayment vendorPayment, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}
