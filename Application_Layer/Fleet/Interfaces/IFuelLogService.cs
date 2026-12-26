using Application_Layer.Common;
using Business_Layer.Fleet;

namespace Application_Layer.Fleet.Interfaces;

/// <summary>Fuel filled in vehicles. Always limited to the caller's own company.</summary>
public interface IFuelLogService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<FuelLog>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<FuelLog>> CreateAsync(FuelLog fuelLog, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<FuelLog>> UpdateAsync(string id, FuelLog fuelLog, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
