using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>Vendor master (market vehicle owners, fuel pumps, workshops and other suppliers). Always limited to the caller's own company.</summary>
public interface IVendorService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Vendor>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Vendor>> CreateAsync(Vendor vendor, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Vendor>> UpdateAsync(string id, Vendor vendor, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
