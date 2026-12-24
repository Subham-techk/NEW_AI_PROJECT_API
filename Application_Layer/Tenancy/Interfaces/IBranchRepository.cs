using Business_Layer.Tenancy;

namespace Application_Layer.Tenancy.Interfaces;

/// <summary>
/// Branch storage. Every method is automatically limited to the caller's company
/// by the tenant filter in AppDbContext, so no method takes a tenant id.
/// </summary>
public interface IBranchRepository
{
    Task<List<BranchMaster>> GetAllAsync(CancellationToken ct = default);

    Task<BranchMaster?> GetByIdAsync(int branchId, CancellationToken ct = default);

    Task<bool> CodeExistsAsync(string branchCode, int? excludeBranchId, CancellationToken ct = default);

    Task AddAsync(BranchMaster branch, CancellationToken ct = default);

    Task SaveChangesAsync(CancellationToken ct = default);
}
