using Application_Layer.Common;
using Application_Layer.Tenancy.DTOs;
using Application_Layer.Tenancy.Interfaces;
using Business_Layer.Tenancy;

namespace Application_Layer.Tenancy.Services;

public class BranchService : IBranchService
{
    private readonly IBranchRepository _branches;

    public BranchService(IBranchRepository branches)
    {
        _branches = branches;
    }

    public async Task<Result<List<BranchDto>>> GetAllAsync(CancellationToken ct = default)
    {
        var branches = await _branches.GetAllAsync(ct);
        return Result.Ok(branches.Select(ToDto).ToList());
    }

    public async Task<Result<BranchDto>> GetByIdAsync(int branchId, CancellationToken ct = default)
    {
        var branch = await _branches.GetByIdAsync(branchId, ct);
        if (branch is null)
            return Result.NotFound("Branch not found.");

        return Result.Ok(ToDto(branch));
    }

    public async Task<Result<BranchDto>> CreateAsync(SaveBranchRequestDto request, CancellationToken ct = default)
    {
        var code = request.BranchCode.Trim().ToUpperInvariant();

        if (await _branches.CodeExistsAsync(code, excludeBranchId: null, ct))
            return Result.Conflict($"Branch code '{code}' is already used in your company.");

        // TenantId is stamped by AppDbContext from the logged-in user.
        var branch = new BranchMaster { BranchCode = code };
        Apply(request, branch);

        await _branches.AddAsync(branch, ct);
        await _branches.SaveChangesAsync(ct);

        return Result.Ok(ToDto(branch), "Branch created.");
    }

    public async Task<Result<BranchDto>> UpdateAsync(int branchId, SaveBranchRequestDto request, CancellationToken ct = default)
    {
        var branch = await _branches.GetByIdAsync(branchId, ct);
        if (branch is null)
            return Result.NotFound("Branch not found.");

        var code = request.BranchCode.Trim().ToUpperInvariant();

        if (await _branches.CodeExistsAsync(code, excludeBranchId: branchId, ct))
            return Result.Conflict($"Branch code '{code}' is already used in your company.");

        branch.BranchCode = code;
        Apply(request, branch);

        await _branches.SaveChangesAsync(ct);

        return Result.Ok(ToDto(branch), "Branch updated.");
    }

    public async Task<Result<BranchDto>> SetActiveAsync(int branchId, bool isActive, CancellationToken ct = default)
    {
        var branch = await _branches.GetByIdAsync(branchId, ct);
        if (branch is null)
            return Result.NotFound("Branch not found.");

        branch.IsActive = isActive;
        await _branches.SaveChangesAsync(ct);

        return Result.Ok(ToDto(branch), isActive ? "Branch activated." : "Branch deactivated.");
    }

    private static void Apply(SaveBranchRequestDto request, BranchMaster branch)
    {
        branch.BranchName = request.BranchName.Trim();
        branch.BranchEmail = Clean(request.BranchEmail);
        branch.BranchPhone = Clean(request.BranchPhone);
        branch.BranchAddress = Clean(request.BranchAddress);
        branch.BranchCity = Clean(request.BranchCity);
        branch.BranchState = Clean(request.BranchState);
        branch.BranchPincode = Clean(request.BranchPincode);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static BranchDto ToDto(BranchMaster b) => new()
    {
        BranchId = b.BranchId,
        BranchName = b.BranchName,
        BranchCode = b.BranchCode,
        BranchEmail = b.BranchEmail,
        BranchPhone = b.BranchPhone,
        BranchAddress = b.BranchAddress,
        BranchCity = b.BranchCity,
        BranchState = b.BranchState,
        BranchPincode = b.BranchPincode,
        IsActive = b.IsActive,
        CreatedDate = b.CreatedDate
    };
}
