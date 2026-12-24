using Microsoft.AspNetCore.Identity;

namespace Infrastructure_Layer.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Company the user belongs to. Null only for accounts created before companies existed.</summary>
    public int? TenantId { get; set; }

    /// <summary>Optional branch of that company the user works at.</summary>
    public int? BranchId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
