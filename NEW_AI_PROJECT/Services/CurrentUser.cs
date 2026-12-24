using Application_Layer.Common;
using System.Security.Claims;

namespace NEW_AI_PROJECT.Services;

/// <summary>Reads the caller's identity and company from the validated JWT of the current request.</summary>
public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? UserId => Principal?.FindFirstValue(AppClaims.UserId);

    public int? TenantId => ReadInt(AppClaims.TenantId);

    public int? BranchId => ReadInt(AppClaims.BranchId);

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    private int? ReadInt(string claimType) =>
        int.TryParse(Principal?.FindFirstValue(claimType), out var value) ? value : null;
}
