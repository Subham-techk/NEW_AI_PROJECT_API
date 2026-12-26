using Application_Layer.Common;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Interfaces;

/// <summary>Driver and trip settlements. Always limited to the caller's own company.</summary>
public interface ISettlementService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Settlement>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Settlement>> CreateAsync(Settlement settlement, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Settlement>> UpdateAsync(string id, Settlement settlement, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
