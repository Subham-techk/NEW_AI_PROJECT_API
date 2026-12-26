using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>Driver master. A driver's login is linked to this record by phone number. Always limited to the caller's own company.</summary>
public interface IDriverService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Driver>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Driver>> CreateAsync(Driver driver, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Driver>> UpdateAsync(string id, Driver driver, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
