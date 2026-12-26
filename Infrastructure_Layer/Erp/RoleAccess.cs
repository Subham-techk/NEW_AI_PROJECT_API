using Application_Layer.Common;
using Application_Layer.Erp;
using Business_Layer.Erp;
using Infrastructure_Layer.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Layer.Erp;

/// <summary>
/// Works out what the caller may do from the menus of the caller's role, the same way the UI builds the menu:
/// Admin has everything; a saved role (TenantRoles) with the caller's role name wins; otherwise the
/// standard menus of Dispatcher / Accountant / Driver apply; any other name has no menus.
/// The menus are read once per request.
/// </summary>
public class RoleAccess : IRoleAccess
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private HashSet<string>? _screens;

    public RoleAccess(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    private bool IsAdmin => _currentUser.IsInRole(AppRoles.TenantAdmin);

    public async Task<bool> AllowsAsync(ErpResource resource, ErpAction action, CancellationToken ct = default)
    {
        if (IsAdmin)
            return true;

        var screens = await ScreensAsync(ct);

        switch (action)
        {
            case ErpAction.Read:
                return resource.OpenRead || RolePermissions.IsOffice(screens);

            case ErpAction.Write:
                // The Driver role works on the trips it is given; it does not create or delete trips.
                if (resource.Path == "trips" && AppRoles.FromUi(_currentUser.RoleName) == AppRoles.Driver)
                    return false;
                return resource.WriteScreens.Any(screens.Contains);

            default:
                return resource.UpdateScreens.Any(screens.Contains);
        }
    }

    public async Task<bool> CanOpenAsync(string screen, CancellationToken ct = default) =>
        IsAdmin || (await ScreensAsync(ct)).Contains(screen);

    private async Task<HashSet<string>> ScreensAsync(CancellationToken ct)
    {
        if (_screens is not null)
            return _screens;

        var roleName = _currentUser.RoleName?.Trim() ?? "";

        // LINQ: the saved role of this company with the caller's role name, if there is one.
        var saved = await _db.Set<TenantRole>().AsNoTracking().FirstOrDefaultAsync(r => r.Name == roleName, ct);

        IEnumerable<string> screens = saved is null
            ? RolePermissions.Standard(roleName)
            : string.Equals(saved.Status, RolePermissions.Inactive, StringComparison.OrdinalIgnoreCase)
                ? Array.Empty<string>()
                : saved.Permissions;

        return _screens = new HashSet<string>(screens, StringComparer.OrdinalIgnoreCase);
    }
}
