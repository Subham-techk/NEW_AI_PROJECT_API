using Application_Layer.Common;
using Business_Layer.Sales;

namespace Application_Layer.Sales.Interfaces;

/// <summary>LR / Bilty. The proof of delivery (pod) is part of the LR record. Always limited to the caller's own company.</summary>
public interface ILorryReceiptService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<LorryReceipt>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<LorryReceipt>> CreateAsync(LorryReceipt lorryReceipt, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<LorryReceipt>> UpdateAsync(string id, LorryReceipt lorryReceipt, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
