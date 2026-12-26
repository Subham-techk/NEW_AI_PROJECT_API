using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Security;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Services;

/// <summary>
/// Rate contracts agreed with customers.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IRateContractRepository"/>.
/// </summary>
public class RateContractService : IRateContractService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<RateContract>();

    private readonly IRateContractRepository _rateContractRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public RateContractService(IRateContractRepository rateContractRepository, IRoleAccess access, IRecordUsage usage)
    {
        _rateContractRepository = rateContractRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<RateContract>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _rateContractRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<RateContract>> CreateAsync(RateContract rateContract, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(rateContract.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _rateContractRepository.PrepareForSave(rateContract);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _rateContractRepository.ExistsAsync(rateContract.Id, ct))
            return Result.Conflict("This rate contract already exists.");

        if (await ContractNoIsUsedAsync(rateContract, ct))
            return ContractNoIsUsed(rateContract);

        var saved = await _rateContractRepository.AddAsync(rateContract, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return ContractNoIsUsed(rateContract);

        return Result.Ok(rateContract, "Rate contract created.");
    }

    public async Task<Result<RateContract>> UpdateAsync(string id, RateContract rateContract, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(rateContract.Id) && rateContract.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        rateContract.Id = id;

        var problem = _rateContractRepository.PrepareForSave(rateContract);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await ContractNoIsUsedAsync(rateContract, ct))
            return ContractNoIsUsed(rateContract);

        var saved = await _rateContractRepository.UpdateAsync(rateContract, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return ContractNoIsUsed(rateContract);

        return Result.Ok(rateContract, "Rate contract updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _rateContractRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _rateContractRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Rate contract deleted.");
    }

    /// <summary>Contract number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> ContractNoIsUsedAsync(RateContract rateContract, CancellationToken ct)
    {
        if (rateContract.ContractNo == "")
            return false;

        return await _rateContractRepository.ContractNoExistsAsync(rateContract.ContractNo, exceptId: rateContract.Id, ct);
    }

    private static Failure ContractNoIsUsed(RateContract rateContract) =>
        Result.Conflict($"Contract number '{rateContract.ContractNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with rate contract records.");

    private static Failure NotFound() =>
        Result.NotFound("Rate contract not found.");
}
