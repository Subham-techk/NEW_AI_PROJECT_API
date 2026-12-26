using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Security;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Services;

/// <summary>
/// Driver master. A driver's login is linked to this record by phone number.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IDriverRepository"/>.
/// </summary>
public class DriverService : IDriverService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Driver>();

    private readonly IDriverRepository _driverRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public DriverService(IDriverRepository driverRepository, IRoleAccess access, IRecordUsage usage)
    {
        _driverRepository = driverRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Driver>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _driverRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Driver>> CreateAsync(Driver driver, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(driver.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _driverRepository.PrepareForSave(driver);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _driverRepository.ExistsAsync(driver.Id, ct))
            return Result.Conflict("This driver already exists.");

        if (await CodeIsUsedAsync(driver, ct))
            return CodeIsUsed(driver);

        var saved = await _driverRepository.AddAsync(driver, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return CodeIsUsed(driver);

        return Result.Ok(driver, "Driver created.");
    }

    public async Task<Result<Driver>> UpdateAsync(string id, Driver driver, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(driver.Id) && driver.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        driver.Id = id;

        var problem = _driverRepository.PrepareForSave(driver);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await CodeIsUsedAsync(driver, ct))
            return CodeIsUsed(driver);

        var saved = await _driverRepository.UpdateAsync(driver, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return CodeIsUsed(driver);

        return Result.Ok(driver, "Driver updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _driverRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _driverRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Driver deleted.");
    }

    /// <summary>Driver code must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> CodeIsUsedAsync(Driver driver, CancellationToken ct)
    {
        if (driver.Code == "")
            return false;

        return await _driverRepository.CodeExistsAsync(driver.Code, exceptId: driver.Id, ct);
    }

    private static Failure CodeIsUsed(Driver driver) =>
        Result.Conflict($"Driver code '{driver.Code}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with driver records.");

    private static Failure NotFound() =>
        Result.NotFound("Driver not found.");
}
