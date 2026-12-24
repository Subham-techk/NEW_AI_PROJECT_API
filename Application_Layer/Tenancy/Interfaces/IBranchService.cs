using Application_Layer.Common;
using Application_Layer.Tenancy.DTOs;

namespace Application_Layer.Tenancy.Interfaces;

public interface IBranchService
{
    Task<Result<List<BranchDto>>> GetAllAsync(CancellationToken ct = default);

    Task<Result<BranchDto>> GetByIdAsync(int branchId, CancellationToken ct = default);

    Task<Result<BranchDto>> CreateAsync(SaveBranchRequestDto request, CancellationToken ct = default);

    Task<Result<BranchDto>> UpdateAsync(int branchId, SaveBranchRequestDto request, CancellationToken ct = default);

    Task<Result<BranchDto>> SetActiveAsync(int branchId, bool isActive, CancellationToken ct = default);
}
