using Application_Layer.Common;
using Application_Layer.Sales.Interfaces;
using Application_Layer.Security;
using Business_Layer.Sales;

namespace Application_Layer.Sales.Services;

/// <summary>
/// Quotations given to customers.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IQuotationRepository"/>.
/// </summary>
public class QuotationService : IQuotationService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Quotation>();

    private readonly IQuotationRepository _quotationRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public QuotationService(IQuotationRepository quotationRepository, IRoleAccess access, IRecordUsage usage)
    {
        _quotationRepository = quotationRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Quotation>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _quotationRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Quotation>> CreateAsync(Quotation quotation, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(quotation.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _quotationRepository.PrepareForSave(quotation);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _quotationRepository.ExistsAsync(quotation.Id, ct))
            return Result.Conflict("This quotation already exists.");

        if (await QuoteNoIsUsedAsync(quotation, ct))
            return QuoteNoIsUsed(quotation);

        var saved = await _quotationRepository.AddAsync(quotation, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return QuoteNoIsUsed(quotation);

        return Result.Ok(quotation, "Quotation created.");
    }

    public async Task<Result<Quotation>> UpdateAsync(string id, Quotation quotation, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(quotation.Id) && quotation.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        quotation.Id = id;

        var problem = _quotationRepository.PrepareForSave(quotation);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await QuoteNoIsUsedAsync(quotation, ct))
            return QuoteNoIsUsed(quotation);

        var saved = await _quotationRepository.UpdateAsync(quotation, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return QuoteNoIsUsed(quotation);

        return Result.Ok(quotation, "Quotation updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _quotationRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _quotationRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Quotation deleted.");
    }

    /// <summary>Quote number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> QuoteNoIsUsedAsync(Quotation quotation, CancellationToken ct)
    {
        if (quotation.QuoteNo == "")
            return false;

        return await _quotationRepository.QuoteNoExistsAsync(quotation.QuoteNo, exceptId: quotation.Id, ct);
    }

    private static Failure QuoteNoIsUsed(Quotation quotation) =>
        Result.Conflict($"Quote number '{quotation.QuoteNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with quotation records.");

    private static Failure NotFound() =>
        Result.NotFound("Quotation not found.");
}
