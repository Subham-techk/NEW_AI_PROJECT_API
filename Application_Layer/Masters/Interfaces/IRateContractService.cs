using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>Rate contracts agreed with customers. Always limited to the caller's own company.</summary>
public interface IRateContractService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<RateContract>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<RateContract>> CreateAsync(RateContract rateContract, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<RateContract>> UpdateAsync(string id, RateContract rateContract, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
