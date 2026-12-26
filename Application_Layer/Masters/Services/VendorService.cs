using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Security;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Services;

/// <summary>
/// Vendor master (market vehicle owners, fuel pumps, workshops and other suppliers).
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IVendorRepository"/>.
/// </summary>
public class VendorService : IVendorService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Vendor>();

    private readonly IVendorRepository _vendorRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public VendorService(IVendorRepository vendorRepository, IRoleAccess access, IRecordUsage usage)
    {
        _vendorRepository = vendorRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Vendor>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _vendorRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Vendor>> CreateAsync(Vendor vendor, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(vendor.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _vendorRepository.PrepareForSave(vendor);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _vendorRepository.ExistsAsync(vendor.Id, ct))
            return Result.Conflict("This vendor already exists.");

        if (await CodeIsUsedAsync(vendor, ct))
            return CodeIsUsed(vendor);

        var saved = await _vendorRepository.AddAsync(vendor, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return CodeIsUsed(vendor);

        return Result.Ok(vendor, "Vendor created.");
    }

    public async Task<Result<Vendor>> UpdateAsync(string id, Vendor vendor, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(vendor.Id) && vendor.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        vendor.Id = id;

        var problem = _vendorRepository.PrepareForSave(vendor);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await CodeIsUsedAsync(vendor, ct))
            return CodeIsUsed(vendor);

        var saved = await _vendorRepository.UpdateAsync(vendor, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return CodeIsUsed(vendor);

        return Result.Ok(vendor, "Vendor updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _vendorRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _vendorRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Vendor deleted.");
    }

    /// <summary>Vendor code must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> CodeIsUsedAsync(Vendor vendor, CancellationToken ct)
    {
        if (vendor.Code == "")
            return false;

        return await _vendorRepository.CodeExistsAsync(vendor.Code, exceptId: vendor.Id, ct);
    }

    private static Failure CodeIsUsed(Vendor vendor) =>
        Result.Conflict($"Vendor code '{vendor.Code}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with vendor records.");

    private static Failure NotFound() =>
        Result.NotFound("Vendor not found.");
}
