using Application_Layer.Common;
using Application_Layer.Dispatch.Interfaces;
using Application_Layer.Security;
using Business_Layer.Dispatch;

namespace Application_Layer.Dispatch.Services;

/// <summary>
/// Trips. Advances, expenses and tracking events are part of the trip record.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="ITripRepository"/>.
/// </summary>
public class TripService : ITripService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<Trip>();

    private readonly ITripRepository _tripRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public TripService(ITripRepository tripRepository, IRoleAccess access, IRecordUsage usage)
    {
        _tripRepository = tripRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<Trip>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _tripRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<Trip>> CreateAsync(Trip trip, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(trip.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _tripRepository.PrepareForSave(trip);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _tripRepository.ExistsAsync(trip.Id, ct))
            return Result.Conflict("This trip already exists.");

        if (await TripNoIsUsedAsync(trip, ct))
            return TripNoIsUsed(trip);

        var saved = await _tripRepository.AddAsync(trip, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return TripNoIsUsed(trip);

        return Result.Ok(trip, "Trip created.");
    }

    public async Task<Result<Trip>> UpdateAsync(string id, Trip trip, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(trip.Id) && trip.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        trip.Id = id;

        var problem = _tripRepository.PrepareForSave(trip);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await TripNoIsUsedAsync(trip, ct))
            return TripNoIsUsed(trip);

        var saved = await _tripRepository.UpdateAsync(trip, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return TripNoIsUsed(trip);

        return Result.Ok(trip, "Trip updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _tripRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _tripRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Trip deleted.");
    }

    /// <summary>Trip number must be unique in a company. An empty one is not checked.</summary>
    private async Task<bool> TripNoIsUsedAsync(Trip trip, CancellationToken ct)
    {
        if (trip.TripNo == "")
            return false;

        return await _tripRepository.TripNoExistsAsync(trip.TripNo, exceptId: trip.Id, ct);
    }

    private static Failure TripNoIsUsed(Trip trip) =>
        Result.Conflict($"Trip number '{trip.TripNo}' is already used.");

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with trip records.");

    private static Failure NotFound() =>
        Result.NotFound("Trip not found.");
}
