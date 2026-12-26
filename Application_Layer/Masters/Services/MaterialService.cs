using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Security;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Services;

/// <summary>
/// Material master.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IMaterialRepository"/>.
/// </summary>
public class MaterialService : IMaterialService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Material>();

    private readonly IMaterialRepository _materialRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public MaterialService(IMaterialRepository materialRepository, IRoleAccess access, IRecordUsage usage)
    {
        _materialRepository = materialRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Material>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _materialRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Material>> CreateAsync(Material material, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(material.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _materialRepository.PrepareForSave(material);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _materialRepository.ExistsAsync(material.Id, ct))
            return Result.Conflict("This material already exists.");

        if (await CodeIsUsedAsync(material, ct))
            return CodeIsUsed(material);

        var saved = await _materialRepository.AddAsync(material, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return CodeIsUsed(material);

        return Result.Ok(material, "Material created.");
    }

    public async Task<Result<Material>> UpdateAsync(string id, Material material, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(material.Id) && material.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        material.Id = id;

        var problem = _materialRepository.PrepareForSave(material);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await CodeIsUsedAsync(material, ct))
            return CodeIsUsed(material);

        var saved = await _materialRepository.UpdateAsync(material, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return CodeIsUsed(material);

        return Result.Ok(material, "Material updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _materialRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _materialRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Material deleted.");
    }

    /// <summary>Material code must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> CodeIsUsedAsync(Material material, CancellationToken ct)
    {
        if (material.Code == "")
            return false;

        return await _materialRepository.CodeExistsAsync(material.Code, exceptId: material.Id, ct);
    }

    private static Failure CodeIsUsed(Material material) =>
        Result.Conflict($"Material code '{material.Code}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with material records.");

    private static Failure NotFound() =>
        Result.NotFound("Material not found.");
}
