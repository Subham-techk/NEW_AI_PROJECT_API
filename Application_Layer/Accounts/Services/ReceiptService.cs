using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Application_Layer.Security;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Services;

/// <summary>
/// Money received from customers, with the invoices it is adjusted against.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IReceiptRepository"/>.
/// </summary>
public class ReceiptService : IReceiptService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Receipt>();

    private readonly IReceiptRepository _receiptRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public ReceiptService(IReceiptRepository receiptRepository, IRoleAccess access, IRecordUsage usage)
    {
        _receiptRepository = receiptRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Receipt>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _receiptRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Receipt>> CreateAsync(Receipt receipt, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(receipt.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _receiptRepository.PrepareForSave(receipt);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _receiptRepository.ExistsAsync(receipt.Id, ct))
            return Result.Conflict("This receipt already exists.");

        if (await ReceiptNoIsUsedAsync(receipt, ct))
            return ReceiptNoIsUsed(receipt);

        var saved = await _receiptRepository.AddAsync(receipt, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return ReceiptNoIsUsed(receipt);

        return Result.Ok(receipt, "Receipt created.");
    }

    public async Task<Result<Receipt>> UpdateAsync(string id, Receipt receipt, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(receipt.Id) && receipt.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        receipt.Id = id;

        var problem = _receiptRepository.PrepareForSave(receipt);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await ReceiptNoIsUsedAsync(receipt, ct))
            return ReceiptNoIsUsed(receipt);

        var saved = await _receiptRepository.UpdateAsync(receipt, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return ReceiptNoIsUsed(receipt);

        return Result.Ok(receipt, "Receipt updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _receiptRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _receiptRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Receipt deleted.");
    }

    /// <summary>Receipt number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> ReceiptNoIsUsedAsync(Receipt receipt, CancellationToken ct)
    {
        if (receipt.ReceiptNo == "")
            return false;

        return await _receiptRepository.ReceiptNoExistsAsync(receipt.ReceiptNo, exceptId: receipt.Id, ct);
    }

    private static Failure ReceiptNoIsUsed(Receipt receipt) =>
        Result.Conflict($"Receipt number '{receipt.ReceiptNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with receipt records.");

    private static Failure NotFound() =>
        Result.NotFound("Receipt not found.");
}
