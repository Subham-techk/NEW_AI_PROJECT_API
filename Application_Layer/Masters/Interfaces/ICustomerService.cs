using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>Customer master (consignors, consignees and billing parties). Always limited to the caller's own company.</summary>
public interface ICustomerService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Customer>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Customer>> CreateAsync(Customer customer, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Customer>> UpdateAsync(string id, Customer customer, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
