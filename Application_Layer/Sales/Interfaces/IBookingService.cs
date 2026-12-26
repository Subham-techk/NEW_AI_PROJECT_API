using Application_Layer.Common;
using Business_Layer.Sales;

namespace Application_Layer.Sales.Interfaces;

/// <summary>Bookings (orders) taken from customers. Always limited to the caller's own company.</summary>
public interface IBookingService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<Booking>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<Booking>> CreateAsync(Booking booking, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<Booking>> UpdateAsync(string id, Booking booking, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
