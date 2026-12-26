using Business_Layer.Common;

namespace Business_Layer.Tenancy;

public class BranchMaster : ITenantOwned
{
    /// <summary>Internal key, used by AspNetUsers.BranchId.</summary>
    public int BranchId { get; set; }

    public int TenantId { get; set; }

    /// <summary>
    /// The branch id the UI knows (e.g. "BRA-my4ahx4mti130"). Bookings, LRs, trips and invoices store this value
    /// in their BranchId column. Unique inside a company.
    /// </summary>
    public string PublicId { get; set; } = string.Empty;

    public string BranchName { get; set; } = string.Empty;

    public string BranchCode { get; set; } = string.Empty;

    /// <summary>Head Office, Booking Office, Transit Hub or Godown.</summary>
    public string? BranchType { get; set; }

    public string? BranchEmail { get; set; }

    public string? BranchPhone { get; set; }

    public string? BranchAddress { get; set; }

    public string? BranchCity { get; set; }

    public string? BranchState { get; set; }

    public string? BranchPincode { get; set; }

    public string? Gstin { get; set; }

    /// <summary>Name of the person in charge of the branch.</summary>
    public string? Manager { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
