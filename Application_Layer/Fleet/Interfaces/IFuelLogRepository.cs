using Application_Layer.Common;
using Business_Layer.Fleet;

namespace Application_Layer.Fleet.Interfaces;

/// <summary>
/// Database work for fuel entry records. Every method is limited to the caller's own company
/// by the tenant filter in AppDbContext, so no method takes a company id.
/// </summary>
public interface IFuelLogRepository
{
    /// <summary>All records, newest first.</summary>
    Task<List<FuelLog>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(string id, CancellationToken ct = default);

    /// <summary>True when another record of the company already has this fuel slip number.</summary>
    Task<bool> SlipNoExistsAsync(string slipNo, string exceptId, CancellationToken ct = default);

    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    string? PrepareForSave(FuelLog fuelLog);

    Task<SaveResult> AddAsync(FuelLog fuelLog, CancellationToken ct = default);

    /// <summary>Writes every column of the record over the stored one.</summary>
    Task<SaveResult> UpdateAsync(FuelLog fuelLog, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}
