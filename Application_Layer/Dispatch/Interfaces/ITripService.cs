using Application_Layer.Common;
using Business_Layer.Dispatch;

namespace Application_Layer.Dispatch.Interfaces;

/// <summary>Trips. Advances, expenses and tracking events are part of the trip record. Always limited to the caller's own company.</summary>
public interface ITripService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Trip>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Trip>> CreateAsync(Trip trip, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Trip>> UpdateAsync(string id, Trip trip, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
