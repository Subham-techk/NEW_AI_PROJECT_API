using Application_Layer.Common;
using Application_Layer.Security.Interfaces;
using Application_Layer.Security;
using Business_Layer.Security;

namespace Application_Layer.Security.Services;

/// <summary>
/// Roles and permissions. A role is the list of screens its users may open.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IRoleRepository"/>.
/// </summary>
public class RoleService : IRoleService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<TenantRole>();

    private readonly IRoleRepository _roleRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public RoleService(IRoleRepository roleRepository, IRoleAccess access, IRecordUsage usage)
    {
        _roleRepository = roleRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<TenantRole>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _roleRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<TenantRole>> CreateAsync(TenantRole role, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(role.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _roleRepository.PrepareForSave(role);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _roleRepository.ExistsAsync(role.Id, ct))
            return Result.Conflict("This role already exists.");

        if (await NameIsUsedAsync(role, ct))
            return NameIsUsed(role);

        var saved = await _roleRepository.AddAsync(role, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return NameIsUsed(role);

        return Result.Ok(role, "Role created.");
    }

    public async Task<Result<TenantRole>> UpdateAsync(string id, TenantRole role, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(role.Id) && role.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        role.Id = id;

        var problem = _roleRepository.PrepareForSave(role);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await NameIsUsedAsync(role, ct))
            return NameIsUsed(role);

        var saved = await _roleRepository.UpdateAsync(role, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return NameIsUsed(role);

        return Result.Ok(role, "Role updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _roleRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _roleRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Role deleted.");
    }

    /// <summary>Role name must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> NameIsUsedAsync(TenantRole role, CancellationToken ct)
    {
        if (role.Name == "")
            return false;

        return await _roleRepository.NameExistsAsync(role.Name, exceptId: role.Id, ct);
    }

    private static Failure NameIsUsed(TenantRole role) =>
        Result.Conflict($"Role name '{role.Name}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with role records.");

    private static Failure NotFound() =>
        Result.NotFound("Role not found.");
}
