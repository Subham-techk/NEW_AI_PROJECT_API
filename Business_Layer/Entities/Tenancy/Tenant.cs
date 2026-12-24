namespace Business_Layer.Tenancy;

/// <summary>A company using the system. Every other business row hangs off a tenant.</summary>
public class Tenant
{
    public int TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? BusinessType { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? GstNumber { get; set; }

    public string? PanNumber { get; set; }

    public string? Address { get; set; }

    public string? Country { get; set; }

    public string? State { get; set; }

    public string? City { get; set; }

    public string? Pincode { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
