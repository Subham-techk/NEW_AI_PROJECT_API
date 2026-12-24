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

    bool IsInRole(string role);
}
