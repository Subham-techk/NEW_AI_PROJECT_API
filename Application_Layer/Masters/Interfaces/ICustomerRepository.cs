using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>
/// Database work for customer records. Every method is limited to the caller's own company
/// by the tenant filter in AppDbContext, so no method takes a company id.
/// </summary>
public interface ICustomerRepository
{
    /// <summary>All records, newest first.</summary>
    Task<List<Customer>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(string id, CancellationToken ct = default);

    /// <summary>True when another record of the company already has this customer code.</summary>
    Task<bool> CodeExistsAsync(string code, string exceptId, CancellationToken ct = default);

    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    string? PrepareForSave(Customer customer);

    Task<SaveResult> AddAsync(Customer customer, CancellationToken ct = default);

    /// <summary>Writes every column of the record over the stored one.</summary>
    Task<SaveResult> UpdateAsync(Customer customer, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}
