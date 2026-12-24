namespace Application_Layer.Common;

public static class AppRoles
{
    /// <summary>Company administrator: manages the company's branches and users.</summary>
    public const string TenantAdmin = "TenantAdmin";

    /// <summary>Normal company user.</summary>
    public const string User = "User";

    public static readonly string[] All = { TenantAdmin, User };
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
}

public static class AppPolicies
{
    /// <summary>Caller's token must carry a company.</summary>
    public const string TenantUser = "TenantUser";

    /// <summary>Caller must be an administrator of their company.</summary>
    public const string TenantAdmin = "TenantAdmin";
}
