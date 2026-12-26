using Application_Layer.Common;

namespace Application_Layer.Security;

/// <summary>
/// A role is a set of menu routes ("/sales/bookings", "/accounts/invoices" ...), exactly as the UI's
/// Roles &amp; Permissions screen saves it. The four standard roles work without a saved row; their
/// menus below are the same as in the UI (TMS_UI/src/app/core/services/navigation.config.ts) and
/// must be kept in step with it.
/// </summary>
public static class RolePermissions
{
    public const string Inactive = "Inactive";

    public const string CompanyScreen = "/admin/company";
    public const string BranchesScreen = "/admin/branches";

    private static readonly string[] Dispatcher =
    {
        "/masters/customers", "/masters/vendors", "/masters/vehicles", "/masters/drivers", "/masters/routes", "/masters/materials",
        "/sales/quotations", "/sales/bookings", "/sales/lr",
        "/dispatch/trips", "/dispatch/tracking", "/dispatch/pod",
        "/fleet/fuel", "/fleet/maintenance", "/fleet/tyres", "/fleet/compliance"
    };

    private static readonly string[] Accountant =
    {
        "/masters/customers", "/masters/vendors", "/masters/rates",
        "/sales/lr", "/dispatch/pod",
        "/accounts/invoices", "/accounts/receipts", "/accounts/vendor-payments", "/accounts/settlements", "/accounts/vouchers", "/accounts/cashbook",
        "/reports/trip-profit", "/reports/outstanding", "/reports/customer-ledger", "/reports/vehicle", "/reports/lr-register", "/reports/gst"
    };

    private static readonly string[] Driver = { "/dispatch/trips", "/dispatch/tracking", "/fleet/fuel" };

    /// <summary>Screens of someone who only works on the road. A role with any other screen is an office role.</summary>
    private static readonly HashSet<string> RoadScreens = new(Driver) { "/dashboard" };

    /// <summary>Menus of a standard role the company has not changed. Empty for any other name.</summary>
    public static IReadOnlyCollection<string> Standard(string? roleName) => AppRoles.FromUi(roleName) switch
    {
        AppRoles.Dispatcher => Dispatcher,
        AppRoles.Accountant => Accountant,
        AppRoles.Driver => Driver,
        _ => Array.Empty<string>()
    };

    /// <summary>Office roles may read all business lists; road-only roles read just what trips and fuel need.</summary>
    public static bool IsOffice(IEnumerable<string> screens) => screens.Any(s => !RoadScreens.Contains(s));
}

/// <summary>Answers "may the caller do this?" from the menus of the caller's role.</summary>
public interface IRoleAccess
{
    Task<bool> AllowsAsync(ErpResource resource, ErpAction action, CancellationToken ct = default);

    /// <summary>Whether the caller's role has this menu route. Admin has every route.</summary>
    Task<bool> CanOpenAsync(string screen, CancellationToken ct = default);
}
