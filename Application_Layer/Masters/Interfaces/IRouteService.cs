using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>Route master. Always limited to the caller's own company.</summary>
public interface IRouteService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<RouteMaster>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<RouteMaster>> CreateAsync(RouteMaster route, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<RouteMaster>> UpdateAsync(string id, RouteMaster route, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
