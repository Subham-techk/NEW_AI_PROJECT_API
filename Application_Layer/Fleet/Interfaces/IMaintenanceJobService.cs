using Application_Layer.Common;
using Business_Layer.Fleet;

namespace Application_Layer.Fleet.Interfaces;

/// <summary>Vehicle maintenance and repair jobs. Always limited to the caller's own company.</summary>
public interface IMaintenanceJobService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<MaintenanceJob>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<MaintenanceJob>> CreateAsync(MaintenanceJob maintenanceJob, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<MaintenanceJob>> UpdateAsync(string id, MaintenanceJob maintenanceJob, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
