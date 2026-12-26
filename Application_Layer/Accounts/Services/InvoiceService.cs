using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Application_Layer.Security;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Services;

/// <summary>
/// Freight invoices raised on customers.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IInvoiceRepository"/>.
/// </summary>
public class InvoiceService : IInvoiceService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<FreightInvoice>();

    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public InvoiceService(IInvoiceRepository invoiceRepository, IRoleAccess access, IRecordUsage usage)
    {
        _invoiceRepository = invoiceRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<FreightInvoice>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _invoiceRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<FreightInvoice>> CreateAsync(FreightInvoice invoice, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(invoice.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _invoiceRepository.PrepareForSave(invoice);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _invoiceRepository.ExistsAsync(invoice.Id, ct))
            return Result.Conflict("This invoice already exists.");

        if (await InvoiceNoIsUsedAsync(invoice, ct))
            return InvoiceNoIsUsed(invoice);

        var saved = await _invoiceRepository.AddAsync(invoice, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return InvoiceNoIsUsed(invoice);

        return Result.Ok(invoice, "Invoice created.");
    }

    public async Task<Result<FreightInvoice>> UpdateAsync(string id, FreightInvoice invoice, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(invoice.Id) && invoice.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        invoice.Id = id;

        var problem = _invoiceRepository.PrepareForSave(invoice);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await InvoiceNoIsUsedAsync(invoice, ct))
            return InvoiceNoIsUsed(invoice);

        var saved = await _invoiceRepository.UpdateAsync(invoice, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return InvoiceNoIsUsed(invoice);

        return Result.Ok(invoice, "Invoice updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _invoiceRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _invoiceRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Invoice deleted.");
    }

    /// <summary>Invoice number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> InvoiceNoIsUsedAsync(FreightInvoice invoice, CancellationToken ct)
    {
        if (invoice.InvoiceNo == "")
            return false;

        return await _invoiceRepository.InvoiceNoExistsAsync(invoice.InvoiceNo, exceptId: invoice.Id, ct);
    }

    private static Failure InvoiceNoIsUsed(FreightInvoice invoice) =>
        Result.Conflict($"Invoice number '{invoice.InvoiceNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with invoice records.");

    private static Failure NotFound() =>
        Result.NotFound("Invoice not found.");
}
