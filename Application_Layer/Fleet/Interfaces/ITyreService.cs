using Application_Layer.Common;
using Business_Layer.Fleet;

namespace Application_Layer.Fleet.Interfaces;

/// <summary>Tyre stock and fitment. Always limited to the caller's own company.</summary>
public interface ITyreService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Tyre>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Tyre>> CreateAsync(Tyre tyre, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Tyre>> UpdateAsync(string id, Tyre tyre, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
