using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>Vehicle master, with the documents of each vehicle. Always limited to the caller's own company.</summary>
public interface IVehicleService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Vehicle>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Vehicle>> CreateAsync(Vehicle vehicle, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Vehicle>> UpdateAsync(string id, Vehicle vehicle, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
