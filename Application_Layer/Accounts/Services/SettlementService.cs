using Application_Layer.Common;
using Application_Layer.Accounts.Interfaces;
using Application_Layer.Security;
using Business_Layer.Accounts;

namespace Application_Layer.Accounts.Services;

/// <summary>
/// Driver and trip settlements.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="ISettlementRepository"/>.
/// </summary>
public class SettlementService : ISettlementService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Settlement>();

    private readonly ISettlementRepository _settlementRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public SettlementService(ISettlementRepository settlementRepository, IRoleAccess access, IRecordUsage usage)
    {
        _settlementRepository = settlementRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Settlement>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _settlementRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Settlement>> CreateAsync(Settlement settlement, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(settlement.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _settlementRepository.PrepareForSave(settlement);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _settlementRepository.ExistsAsync(settlement.Id, ct))
            return Result.Conflict("This driver settlement already exists.");

        if (await SettlementNoIsUsedAsync(settlement, ct))
            return SettlementNoIsUsed(settlement);

        var saved = await _settlementRepository.AddAsync(settlement, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return SettlementNoIsUsed(settlement);

        return Result.Ok(settlement, "Driver settlement created.");
    }

    public async Task<Result<Settlement>> UpdateAsync(string id, Settlement settlement, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(settlement.Id) && settlement.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        settlement.Id = id;

        var problem = _settlementRepository.PrepareForSave(settlement);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await SettlementNoIsUsedAsync(settlement, ct))
            return SettlementNoIsUsed(settlement);

        var saved = await _settlementRepository.UpdateAsync(settlement, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return SettlementNoIsUsed(settlement);

        return Result.Ok(settlement, "Driver settlement updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _settlementRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _settlementRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Driver settlement deleted.");
    }

    /// <summary>Settlement number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> SettlementNoIsUsedAsync(Settlement settlement, CancellationToken ct)
    {
        if (settlement.SettlementNo == "")
            return false;

        return await _settlementRepository.SettlementNoExistsAsync(settlement.SettlementNo, exceptId: settlement.Id, ct);
    }

    private static Failure SettlementNoIsUsed(Settlement settlement) =>
        Result.Conflict($"Settlement number '{settlement.SettlementNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with driver settlement records.");

    private static Failure NotFound() =>
        Result.NotFound("Driver settlement not found.");
}
