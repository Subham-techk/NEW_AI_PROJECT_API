using Application_Layer.Common;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Interfaces;

/// <summary>
/// Database work for route records. Every method is limited to the caller's own company
/// by the tenant filter in AppDbContext, so no method takes a company id.
/// </summary>
public interface IRouteRepository
{
    /// <summary>All records, newest first.</summary>
    Task<List<RouteMaster>> GetAllAsync(CancellationToken ct = default);

    Task<bool> ExistsAsync(string id, CancellationToken ct = default);

    /// <summary>
    /// Makes the record safe to store: missing text becomes "" and missing lists become empty.
    /// Returns a message when a text is longer than its column, otherwise null.
    /// </summary>
    string? PrepareForSave(RouteMaster route);

    Task<SaveResult> AddAsync(RouteMaster route, CancellationToken ct = default);

    /// <summary>Writes every column of the record over the stored one.</summary>
    Task<SaveResult> UpdateAsync(RouteMaster route, CancellationToken ct = default);

    Task DeleteAsync(string id, CancellationToken ct = default);
}
