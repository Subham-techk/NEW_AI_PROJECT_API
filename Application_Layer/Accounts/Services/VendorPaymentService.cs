using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Application_Layer.Security;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Services;

/// <summary>
/// Payments made to vendors (transporters).
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IVendorPaymentRepository"/>.
/// </summary>
public class VendorPaymentService : IVendorPaymentService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<VendorPayment>();

    private readonly IVendorPaymentRepository _vendorPaymentRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public VendorPaymentService(IVendorPaymentRepository vendorPaymentRepository, IRoleAccess access, IRecordUsage usage)
    {
        _vendorPaymentRepository = vendorPaymentRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<VendorPayment>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _vendorPaymentRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<VendorPayment>> CreateAsync(VendorPayment vendorPayment, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(vendorPayment.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _vendorPaymentRepository.PrepareForSave(vendorPayment);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _vendorPaymentRepository.ExistsAsync(vendorPayment.Id, ct))
            return Result.Conflict("This transporter payment already exists.");

        if (await PaymentNoIsUsedAsync(vendorPayment, ct))
            return PaymentNoIsUsed(vendorPayment);

        var saved = await _vendorPaymentRepository.AddAsync(vendorPayment, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return PaymentNoIsUsed(vendorPayment);

        return Result.Ok(vendorPayment, "Transporter payment created.");
    }

    public async Task<Result<VendorPayment>> UpdateAsync(string id, VendorPayment vendorPayment, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(vendorPayment.Id) && vendorPayment.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        vendorPayment.Id = id;

        var problem = _vendorPaymentRepository.PrepareForSave(vendorPayment);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await PaymentNoIsUsedAsync(vendorPayment, ct))
            return PaymentNoIsUsed(vendorPayment);

        var saved = await _vendorPaymentRepository.UpdateAsync(vendorPayment, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return PaymentNoIsUsed(vendorPayment);

        return Result.Ok(vendorPayment, "Transporter payment updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _vendorPaymentRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _vendorPaymentRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Transporter payment deleted.");
    }

    /// <summary>Payment number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> PaymentNoIsUsedAsync(VendorPayment vendorPayment, CancellationToken ct)
    {
        if (vendorPayment.PaymentNo == "")
            return false;

        return await _vendorPaymentRepository.PaymentNoExistsAsync(vendorPayment.PaymentNo, exceptId: vendorPayment.Id, ct);
    }

    private static Failure PaymentNoIsUsed(VendorPayment vendorPayment) =>
        Result.Conflict($"Payment number '{vendorPayment.PaymentNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with transporter payment records.");

    private static Failure NotFound() =>
        Result.NotFound("Transporter payment not found.");
}
