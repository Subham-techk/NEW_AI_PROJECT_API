using Application_Layer.Common;
using Application_Layer.Masters.Interfaces;
using Application_Layer.Security;
using Business_Layer.Masters;

namespace Application_Layer.Masters.Services;

/// <summary>
/// Route master.
/// This class holds the rules (who may do it, what is valid, what must be unique).
/// The database work is done by <see cref="IRouteRepository"/>.
/// </summary>
public class RouteService : IRouteService
{
    /// <summary>Which screens (roles) may read and change this data. See ErpResources.</summary>
    private static readonly ErpResource Resource = ErpResources.Of<RouteMaster>();

    private readonly IRouteRepository _routeRepository;
    private readonly IRoleAccess _access;
    private readonly IRecordUsage _usage;

    public RouteService(IRouteRepository routeRepository, IRoleAccess access, IRecordUsage usage)
    {
        _routeRepository = routeRepository;
        _access = access;
        _usage = usage;
    }

    public async Task<Result<List<RouteMaster>>> GetAllAsync(CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Read, ct))
            return NotAllowed();

        var list = await _routeRepository.GetAllAsync(ct);

        return Result.Ok(list);
    }

    public async Task<Result<RouteMaster>> CreateAsync(RouteMaster route, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!RecordId.IsValid(route.Id))
            return Result.Invalid(RecordId.InvalidMessage);

        var problem = _routeRepository.PrepareForSave(route);
        if (problem is not null)
            return Result.Invalid(problem);

        if (await _routeRepository.ExistsAsync(route.Id, ct))
            return Result.Conflict("This route already exists.");

        var saved = await _routeRepository.AddAsync(route, ct);

        // Someone else saved the same record at the same moment; the database refused the second one.
        if (saved == SaveResult.Duplicate)
            return Result.Conflict("This route already exists.");

        return Result.Ok(route, "Route created.");
    }

    public async Task<Result<RouteMaster>> UpdateAsync(string id, RouteMaster route, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Update, ct))
            return NotAllowed();

        if (!string.IsNullOrEmpty(route.Id) && route.Id != id)
            return Result.Invalid("The id in the body does not match the id in the URL.");

        if (!RecordId.IsValid(id))
            return NotFound();

        route.Id = id;

        var problem = _routeRepository.PrepareForSave(route);
        if (problem is not null)
            return Result.Invalid(problem);

        var saved = await _routeRepository.UpdateAsync(route, ct);

        if (saved == SaveResult.NotFound)
            return NotFound();

        if (saved == SaveResult.Duplicate)
            return Result.Conflict("This route already exists.");

        return Result.Ok(route, "Route updated.");
    }

    public async Task<Result<bool>> DeleteAsync(string id, CancellationToken ct = default)
    {
        if (!await _access.AllowsAsync(Resource, ErpAction.Write, ct))
            return NotAllowed();

        if (!await _routeRepository.ExistsAsync(id, ct))
            return NotFound();

        // Checks every table that can still refer to this record (stored procedure).
        var usedBy = await _usage.GetAsync(Resource.Path, id, ct);
        if (usedBy is not null)
            return Result.Conflict(usedBy);

        await _routeRepository.DeleteAsync(id, ct);

        return Result.Ok(true, "Route deleted.");
    }

    private static Failure NotAllowed() =>
        Result.Forbidden("Your role is not allowed to do this with route records.");

    private static Failure NotFound() =>
        Result.NotFound("Route not found.");
}
