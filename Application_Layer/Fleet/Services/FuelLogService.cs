using Application_Layer.Common;
using Application_Layer.Fleet.Interfaces;
using Application_Layer.Security;
using Business_Layer.Fleet;

namespace Application_Layer.Fleet.Services;

/// <summary>
/// Fuel filled in vehicles.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IFuelLogRepository"/>.
/// </summary>
public class FuelLogService : IFuelLogService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<FuelLog>();

    private readonly IFuelLogRepository _fuelLogRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public FuelLogService(IFuelLogRepository fuelLogRepository, IRoleAccess access, IRecordUsage usage)
    {
        _fuelLogRepository = fuelLogRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<FuelLog>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _fuelLogRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<FuelLog>> CreateAsync(FuelLog fuelLog, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(fuelLog.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _fuelLogRepository.PrepareForSave(fuelLog);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _fuelLogRepository.ExistsAsync(fuelLog.Id, ct))
            return Result.Conflict("This fuel entry already exists.");

        if (await SlipNoIsUsedAsync(fuelLog, ct))
            return SlipNoIsUsed(fuelLog);

        var saved = await _fuelLogRepository.AddAsync(fuelLog, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return SlipNoIsUsed(fuelLog);

        return Result.Ok(fuelLog, "Fuel entry created.");
    }

    public async Task<Result<FuelLog>> UpdateAsync(string id, FuelLog fuelLog, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(fuelLog.Id) && fuelLog.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        fuelLog.Id = id;

        var problem = _fuelLogRepository.PrepareForSave(fuelLog);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await SlipNoIsUsedAsync(fuelLog, ct))
            return SlipNoIsUsed(fuelLog);

        var saved = await _fuelLogRepository.UpdateAsync(fuelLog, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return SlipNoIsUsed(fuelLog);

        return Result.Ok(fuelLog, "Fuel entry updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _fuelLogRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _fuelLogRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Fuel entry deleted.");
    }

    /// <summary>Fuel slip number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> SlipNoIsUsedAsync(FuelLog fuelLog, CancellationToken ct)
    {
        if (fuelLog.SlipNo == "")
            return false;

        return await _fuelLogRepository.SlipNoExistsAsync(fuelLog.SlipNo, exceptId: fuelLog.Id, ct);
    }

    private static Failure SlipNoIsUsed(FuelLog fuelLog) =>
        Result.Conflict($"Fuel slip number '{fuelLog.SlipNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with fuel entry records.");

    private static Failure NotFound() =>
        Result.NotFound("Fuel entry not found.");
}
