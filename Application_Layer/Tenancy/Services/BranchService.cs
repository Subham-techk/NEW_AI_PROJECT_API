using Application_Layer.Common;
using Application_Layer.Security;
using Application_Layer.Tenancy.DTOs;
using Application_Layer.Tenancy.Interfaces;
using Business_Layer.Tenancy;

namespace Application_Layer.Tenancy.Services;

public class BranchService : IBranchService
{
    public const string ResourcePath = "branches";

    private const string Active = "Active";
    private const string Inactive = "Inactive";

    private readonly IBranchRepository _branches;
    private readonly IRecordUsage _usage;
    private readonly IRoleAccess _access;

    public BranchService(IBranchRepository branches, IRecordUsage usage, IRoleAccess access)
    {
        _access = access;
        _branches = branches;
        _usage = usage;
    }

    public async Task<Result<List<BranchDto>>> GetAllAsync(CancellationToken ct = default)
    {
        var branches = await _branches.GetAllAsync(ct);
        return Result.Ok(branches.Select(ToDto).ToList());
    }

    public async Task<Result<BranchDto>> CreateAsync(BranchDto request, CancellationToken ct = default)
    {
        if (!await CanManageAsync(ct))
            return NotAllowed;

        if (!RecordId.IsValid(request.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        if (await _branches.PublicIdExistsAsync(request.Id, ct))
            return Result.Conflict("This branch already exists.");

        var code = request.Code.Trim().ToUpperInvariant();

        if (await _branches.CodeExistsAsync(code, excludeBranchId: null, ct))
            return Result.Conflict($"Branch code '{code}' is already used in your company.");

        // TenantId is stamped by AppDbContext from the logged-in user.
        var branch = new BranchMaster { PublicId = request.Id, BranchCode = code };
        Apply(request, branch);

        await _branches.AddAsync(branch, ct);
        await _branches.SaveChangesAsync(ct);

        return Result.Ok(ToDto(branch), "Branch created.");
    }

    public async Task<Result<BranchDto>> UpdateAsync(string id, BranchDto request, CancellationToken ct = default)
    {
        if (!await CanManageAsync(ct))
            return NotAllowed;

        if (!string.IsNullOrEmpty(request.Id) && request.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        var branch = await _branches.GetByPublicIdAsync(id, ct);
        if (branch is null)
            return Result.NotFound("Branch not found.");

        var code = request.Code.Trim().ToUpperInvariant();

        if (await _branches.CodeExistsAsync(code, excludeBranchId: branch.BranchId, ct))
            return Result.Conflict($"Branch code '{code}' is already used in your company.");

        branch.BranchCode = code;
        Apply(request, branch);

        await _branches.SaveChangesAsync(ct);

        return Result.Ok(ToDto(branch), "Branch updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await CanManageAsync(ct))
            return NotAllowed;

        var branch = await _branches.GetByPublicIdAsync(id, ct);
        if (branch is null)
            return Result.NotFound("Branch not found.");

        var usage = await _usage.GetAsync(ResourcePath, id, ct);
        if (usage is not null)
            return Result.Conflict(usage);

        _branches.Remove(branch);
        await _branches.SaveChangesAsync(ct);

        return Result.Ok(true, "Branch deleted.");
    }

    /// <summary>Admin, or a role that has the Branches screen ticked.</summary>
    private Task<bool> CanManageAsync(CancellationToken ct) => _access.CanOpenAsync(RolePermissions.BranchesScreen, ct);

    private static Failure NotAllowed => Result.Forbidden("Your role is not allowed to change branches.");

    private static void Apply(BranchDto request, BranchMaster branch)
    {
        branch.BranchName = request.Name.Trim();
        branch.BranchType = Clean(request.Type);
        branch.BranchPhone = Clean(request.Phone);
        branch.BranchAddress = Clean(request.Address);
        branch.BranchCity = Clean(request.City);
        branch.BranchState = Clean(request.State);
        branch.BranchPincode = Clean(request.Pincode);
        branch.Gstin = Clean(request.Gstin)?.ToUpperInvariant();
        branch.Manager = Clean(request.Manager);
        branch.IsActive = !string.Equals(request.Status?.Trim(), Inactive, StringComparison.OrdinalIgnoreCase);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static BranchDto ToDto(BranchMaster b) => new()
    {
        Id = b.PublicId,
        Code = b.BranchCode,
        Name = b.BranchName,
        Type = b.BranchType ?? "",
        Address = b.BranchAddress ?? "",
        City = b.BranchCity ?? "",
        State = b.BranchState ?? "",
        Pincode = b.BranchPincode ?? "",
        Gstin = b.Gstin ?? "",
        Manager = b.Manager ?? "",
        Phone = b.BranchPhone ?? "",
        Status = b.IsActive ? Active : Inactive
    };
}
