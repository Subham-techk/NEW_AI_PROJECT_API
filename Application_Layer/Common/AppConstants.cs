namespace Application_Layer.Common;

/// <summary>Role names as stored in AspNetRoles and written into the token.</summary>
public static class AppRoles
{
    /// <summary>Company administrator: everything, including company profile, branches and users. Shown as "Admin" in the UI.</summary>
    public const string TenantAdmin = "TenantAdmin";

    /// <summary>Traffic in-charge: masters, booking, dispatch and fleet.</summary>
    public const string Dispatcher = "Dispatcher";

    /// <summary>Accounts: customers, vendors, billing and accounts.</summary>
    public const string Accountant = "Accountant";

    /// <summary>Driver: trips and fuel.</summary>
    public const string Driver = "Driver";

    /// <summary>
    /// Identity role of every user whose role is one the company created itself (e.g. "Branch Manager").
    /// What such a user may do comes from the menus ticked for that role, not from this name.
    /// </summary>
    public const string User = "User";

    /// <summary>Name the UI uses for <see cref="TenantAdmin"/>.</summary>
    public const string UiAdmin = "Admin";

    /// <summary>The single role name the UI works with: Admin, Dispatcher, Accountant or Driver.</summary>
    public static string ToUi(IEnumerable<string> roles)
    {
        var list = roles as ICollection<string> ?? roles.ToList();
        if (list.Contains(TenantAdmin)) return UiAdmin;
        if (list.Contains(Dispatcher)) return Dispatcher;
        if (list.Contains(Accountant)) return Accountant;
        return Driver;
    }

    /// <summary>Stored role for a role name sent by the UI, or null when the name is not a known role.</summary>
    public static string? FromUi(string? uiRole) => uiRole?.Trim().ToLowerInvariant() switch
    {
        "admin" => TenantAdmin,
        "dispatcher" => Dispatcher,
        "accountant" => Accountant,
        "driver" => Driver,
        _ => null
    };
}

/// <summary>Claim names written into, and read back from, the JWT.</summary>
public static class AppClaims
{
    public const string UserId = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Role = "role";
    public const string TenantId = "tenant_id";
    public const string BranchId = "branch_id";

    /// <summary>Role name as the UI knows it (a company can create its own roles).</summary>
    public const string RoleName = "role_name";
}

public static class AppPolicies
{
    /// <summary>Caller's token must carry a company.</summary>
    public const string TenantUser = "TenantUser";

    /// <summary>Caller must be an administrator of their company.</summary>
    public const string TenantAdmin = "TenantAdmin";
}
