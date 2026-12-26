namespace Application_Layer.Common;

/// <summary>
/// The caller of the current request, read from the validated JWT.
/// The company (tenant) always comes from here, never from the request body or URL.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    string? UserId { get; }

    int? TenantId { get; }

    int? BranchId { get; }

    /// <summary>Role name as the UI knows it: Admin, Dispatcher, Accountant, Driver or a role the company created.</summary>
    string? RoleName { get; }

    bool IsInRole(string role);
}
