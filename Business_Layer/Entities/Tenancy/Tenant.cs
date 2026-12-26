namespace Business_Layer.Tenancy;

/// <summary>
/// A company using the system. Every other business row hangs off a tenant.
/// It also holds the company profile shown on the UI's "Company Profile" screen (GET/PUT /api/company).
/// </summary>
public class Tenant
{
    public int TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? LegalName { get; set; }

    public string? BusinessType { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Website { get; set; }

    public string? GstNumber { get; set; }

    public string? PanNumber { get; set; }

    public string? Cin { get; set; }

    public string? TransporterId { get; set; }

    public string? Address { get; set; }

    public string? Country { get; set; }

    public string? State { get; set; }

    public string? City { get; set; }

    public string? Pincode { get; set; }

    // ---- Bank details printed on the invoice ----
    public string? BankName { get; set; }

    public string? AccountName { get; set; }

    public string? AccountNo { get; set; }

    public string? Ifsc { get; set; }

    public string? BankBranch { get; set; }

    // ---- Document settings ----
    public string? GstMechanism { get; set; }

    public string? LrPrefix { get; set; }

    public string? TripPrefix { get; set; }

    public string? InvoicePrefix { get; set; }

    /// <summary>How many days before an expiry the UI starts showing an alert.</summary>
    public int AlertDays { get; set; } = 30;

    public string? LrTerms { get; set; }

    public string? InvoiceTerms { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
