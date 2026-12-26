using Application_Layer.Common;
using Application_Layer.Sales.Interfaces;
using Application_Layer.Security;
using Business_Layer.Sales;

namespace Application_Layer.Sales.Services;

/// <summary>
/// LR / Bilty. The proof of delivery (pod) is part of the LR record.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="ILorryReceiptRepository"/>.
/// </summary>
public class LorryReceiptService : ILorryReceiptService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<LorryReceipt>();

    private readonly ILorryReceiptRepository _lorryReceiptRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public LorryReceiptService(ILorryReceiptRepository lorryReceiptRepository, IRoleAccess access, IRecordUsage usage)
    {
        _lorryReceiptRepository = lorryReceiptRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<LorryReceipt>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _lorryReceiptRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<LorryReceipt>> CreateAsync(LorryReceipt lorryReceipt, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(lorryReceipt.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _lorryReceiptRepository.PrepareForSave(lorryReceipt);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _lorryReceiptRepository.ExistsAsync(lorryReceipt.Id, ct))
            return Result.Conflict("This LR already exists.");

        if (await LrNoIsUsedAsync(lorryReceipt, ct))
            return LrNoIsUsed(lorryReceipt);

        var saved = await _lorryReceiptRepository.AddAsync(lorryReceipt, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return LrNoIsUsed(lorryReceipt);

        return Result.Ok(lorryReceipt, "LR created.");
    }

    public async Task<Result<LorryReceipt>> UpdateAsync(string id, LorryReceipt lorryReceipt, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(lorryReceipt.Id) && lorryReceipt.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        lorryReceipt.Id = id;

        var problem = _lorryReceiptRepository.PrepareForSave(lorryReceipt);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await LrNoIsUsedAsync(lorryReceipt, ct))
            return LrNoIsUsed(lorryReceipt);

        var saved = await _lorryReceiptRepository.UpdateAsync(lorryReceipt, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return LrNoIsUsed(lorryReceipt);

        return Result.Ok(lorryReceipt, "LR updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _lorryReceiptRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _lorryReceiptRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "LR deleted.");
    }

    /// <summary>LR number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> LrNoIsUsedAsync(LorryReceipt lorryReceipt, CancellationToken ct)
    {
        if (lorryReceipt.LrNo == "")
            return false;

        return await _lorryReceiptRepository.LrNoExistsAsync(lorryReceipt.LrNo, exceptId: lorryReceipt.Id, ct);
    }

    private static Failure LrNoIsUsed(LorryReceipt lorryReceipt) =>
        Result.Conflict($"LR number '{lorryReceipt.LrNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with LR records.");

    private static Failure NotFound() =>
        Result.NotFound("LR not found.");
}
