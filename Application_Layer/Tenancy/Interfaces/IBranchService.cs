using Application_Layer.Common;
using Application_Layer.Tenancy.DTOs;

namespace Application_Layer.Tenancy.Interfaces;

public interface IBranchService
{
    Task<Result<List<BranchDto>>> GetAllAsync(CancellationToken ct = default);

    Task<Result<BranchDto>> CreateAsync(BranchDto request, CancellationToken ct = default);

    Task<Result<BranchDto>> UpdateAsync(string id, BranchDto request, CancellationToken ct = default);

    /// <summary>Deletes the branch. 409 when users, bookings, LRs, trips or invoices still refer to it.</summary>
    Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default);
}
