namespace Business_Layer.Tenancy;

/// <summary>A company using the system. Every other business row hangs off a tenant.</summary>
public class Tenant
{
    public int TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
