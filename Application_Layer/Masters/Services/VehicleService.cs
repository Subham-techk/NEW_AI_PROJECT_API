using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Security;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Services;

/// <summary>
/// Vehicle master, with the documents of each vehicle.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IVehicleRepository"/>.
/// </summary>
public class VehicleService : IVehicleService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Vehicle>();

    private readonly IVehicleRepository _vehicleRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public VehicleService(IVehicleRepository vehicleRepository, IRoleAccess access, IRecordUsage usage)
    {
        _vehicleRepository = vehicleRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Vehicle>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _vehicleRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Vehicle>> CreateAsync(Vehicle vehicle, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(vehicle.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _vehicleRepository.PrepareForSave(vehicle);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _vehicleRepository.ExistsAsync(vehicle.Id, ct))
            return Result.Conflict("This vehicle already exists.");

        if (await RegNoIsUsedAsync(vehicle, ct))
            return RegNoIsUsed(vehicle);

        var saved = await _vehicleRepository.AddAsync(vehicle, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return RegNoIsUsed(vehicle);

        return Result.Ok(vehicle, "Vehicle created.");
    }

    public async Task<Result<Vehicle>> UpdateAsync(string id, Vehicle vehicle, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(vehicle.Id) && vehicle.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        vehicle.Id = id;

        var problem = _vehicleRepository.PrepareForSave(vehicle);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await RegNoIsUsedAsync(vehicle, ct))
            return RegNoIsUsed(vehicle);

        var saved = await _vehicleRepository.UpdateAsync(vehicle, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return RegNoIsUsed(vehicle);

        return Result.Ok(vehicle, "Vehicle updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _vehicleRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _vehicleRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Vehicle deleted.");
    }

    /// <summary>Vehicle number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> RegNoIsUsedAsync(Vehicle vehicle, CancellationToken ct)
    {
        if (vehicle.RegNo == "")
            return false;

        return await _vehicleRepository.RegNoExistsAsync(vehicle.RegNo, exceptId: vehicle.Id, ct);
    }

    private static Failure RegNoIsUsed(Vehicle vehicle) =>
        Result.Conflict($"Vehicle number '{vehicle.RegNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with vehicle records.");

    private static Failure NotFound() =>
        Result.NotFound("Vehicle not found.");
}
