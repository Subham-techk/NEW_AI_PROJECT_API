using Application_Layer.Common;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Interfaces;

/// <summary>Payments made to vendors (transporters). Always limited to the caller's own company.</summary>
public interface IVendorPaymentService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<VendorPayment>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<VendorPayment>> CreateAsync(VendorPayment vendorPayment, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<VendorPayment>> UpdateAsync(string id, VendorPayment vendorPayment, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
