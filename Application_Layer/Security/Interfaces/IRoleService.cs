using Application_Layer.Common;
using Business_Layer.Security;

namespace Application_Layer.Security.Interfaces;

/// <summary>Roles and permissions. A role is the list of screens its users may open. Always limited to the caller's own company.</summary>
public interface IRoleService
{
    /// <summary>All records of the company, newest first.</summary>
    Task<Result<List<TenantRole>>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Saves a new record under the id the UI made. Conflict when it already exists.</summary>
    Task<Result<TenantRole>> CreateAsync(TenantRole role, CancellationToken ct = default);

    /// <summary>Replaces the whole record with the one given.</summary>
    Task<Result<TenantRole>> UpdateAsync(string id, TenantRole role, CancellationToken ct = default);

    /// <summary>Deletes the record. Conflict when other records still use it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
