using Application_Layer.Common;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Interfaces;

/// <summary>Freight invoices raised on customers. Always limited to the caller's own company.</summary>
public interface IInvoiceService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<FreightInvoice>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<FreightInvoice>> CreateAsync(FreightInvoice invoice, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<FreightInvoice>> UpdateAsync(string id, FreightInvoice invoice, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
