using Application_Layer.Common;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Interfaces;

/// <summary>Money received from customers, with the invoices it is adjusted against. Always limited to the caller's own company.</summary>
public interface IReceiptService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Receipt>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Receipt>> CreateAsync(Receipt receipt, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Receipt>> UpdateAsync(string id, Receipt receipt, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
