using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Application_Layer.Security;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Services;

/// <summary>
/// Accounting vouchers.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IVoucherRepository"/>.
/// </summary>
public class VoucherService : IVoucherService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Voucher>();

    private readonly IVoucherRepository _voucherRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public VoucherService(IVoucherRepository voucherRepository, IRoleAccess access, IRecordUsage usage)
    {
        _voucherRepository = voucherRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Voucher>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _voucherRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Voucher>> CreateAsync(Voucher voucher, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(voucher.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _voucherRepository.PrepareForSave(voucher);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _voucherRepository.ExistsAsync(voucher.Id, ct))
            return Result.Conflict("This voucher already exists.");

        if (await VoucherNoIsUsedAsync(voucher, ct))
            return VoucherNoIsUsed(voucher);

        var saved = await _voucherRepository.AddAsync(voucher, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return VoucherNoIsUsed(voucher);

        return Result.Ok(voucher, "Voucher created.");
    }

    public async Task<Result<Voucher>> UpdateAsync(string id, Voucher voucher, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(voucher.Id) && voucher.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        voucher.Id = id;

        var problem = _voucherRepository.PrepareForSave(voucher);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await VoucherNoIsUsedAsync(voucher, ct))
            return VoucherNoIsUsed(voucher);

        var saved = await _voucherRepository.UpdateAsync(voucher, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return VoucherNoIsUsed(voucher);

        return Result.Ok(voucher, "Voucher updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _voucherRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _voucherRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Voucher deleted.");
    }

    /// <summary>Voucher number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> VoucherNoIsUsedAsync(Voucher voucher, CancellationToken ct)
    {
        if (voucher.VoucherNo == "")
            return false;

        return await _voucherRepository.VoucherNoExistsAsync(voucher.VoucherNo, exceptId: voucher.Id, ct);
    }

    private static Failure VoucherNoIsUsed(Voucher voucher) =>
        Result.Conflict($"Voucher number '{voucher.VoucherNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with voucher records.");

    private static Failure NotFound() =>
        Result.NotFound("Voucher not found.");
}
