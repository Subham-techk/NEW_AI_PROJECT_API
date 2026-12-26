using Application_Layer.Common;
using Application_Layer.Fleet.Interfaces;
using Application_Layer.Security;
using Business_Layer.Fleet;

namespace Application_Layer.Fleet.Services;

/// <summary>
/// Vehicle maintenance and repair jobs.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IMaintenanceJobRepository"/>.
/// </summary>
public class MaintenanceJobService : IMaintenanceJobService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<MaintenanceJob>();

    private readonly IMaintenanceJobRepository _maintenanceJobRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public MaintenanceJobService(IMaintenanceJobRepository maintenanceJobRepository, IRoleAccess access, IRecordUsage usage)
    {
        _maintenanceJobRepository = maintenanceJobRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<MaintenanceJob>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _maintenanceJobRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<MaintenanceJob>> CreateAsync(MaintenanceJob maintenanceJob, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(maintenanceJob.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _maintenanceJobRepository.PrepareForSave(maintenanceJob);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _maintenanceJobRepository.ExistsAsync(maintenanceJob.Id, ct))
            return Result.Conflict("This job card already exists.");

        if (await JobNoIsUsedAsync(maintenanceJob, ct))
            return JobNoIsUsed(maintenanceJob);

        var saved = await _maintenanceJobRepository.AddAsync(maintenanceJob, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return JobNoIsUsed(maintenanceJob);

        return Result.Ok(maintenanceJob, "Job card created.");
    }

    public async Task<Result<MaintenanceJob>> UpdateAsync(string id, MaintenanceJob maintenanceJob, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(maintenanceJob.Id) && maintenanceJob.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        maintenanceJob.Id = id;

        var problem = _maintenanceJobRepository.PrepareForSave(maintenanceJob);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await JobNoIsUsedAsync(maintenanceJob, ct))
            return JobNoIsUsed(maintenanceJob);

        var saved = await _maintenanceJobRepository.UpdateAsync(maintenanceJob, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return JobNoIsUsed(maintenanceJob);

        return Result.Ok(maintenanceJob, "Job card updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _maintenanceJobRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _maintenanceJobRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Job card deleted.");
    }

    /// <summary>Job number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> JobNoIsUsedAsync(MaintenanceJob maintenanceJob, CancellationToken ct)
    {
        if (maintenanceJob.JobNo == "")
            return false;

        return await _maintenanceJobRepository.JobNoExistsAsync(maintenanceJob.JobNo, exceptId: maintenanceJob.Id, ct);
    }

    private static Failure JobNoIsUsed(MaintenanceJob maintenanceJob) =>
        Result.Conflict($"Job number '{maintenanceJob.JobNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with job card records.");

    private static Failure NotFound() =>
        Result.NotFound("Job card not found.");
}
