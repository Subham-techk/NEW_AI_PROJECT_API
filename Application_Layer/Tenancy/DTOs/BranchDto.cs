using System.ComponentModel.DataAnnotations;

namespace Application_Layer.Tenancy.DTOs;

public class BranchDto
{
    public int BranchId { get; set; }

    public string BranchName { get; set; } = string.Empty;

    public string BranchCode { get; set; } = string.Empty;

    public string? BranchEmail { get; set; }

    public string? BranchPhone { get; set; }

    public string? BranchAddress { get; set; }

    public string? BranchCity { get; set; }

    public string? BranchState { get; set; }

    public string? BranchPincode { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedDate { get; set; }
}

/// <summary>Body for creating or updating a branch. There is deliberately no TenantId: it comes from the token.</summary>
public class SaveBranchRequestDto
{
    [Required, StringLength(150)]
    public string BranchName { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string BranchCode { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? BranchEmail { get; set; }

    [Phone, StringLength(20)]
    public string? BranchPhone { get; set; }

    [StringLength(500)]
    public string? BranchAddress { get; set; }

    [StringLength(100)]
    public string? BranchCity { get; set; }

    [StringLength(100)]
    public string? BranchState { get; set; }

    [StringLength(10)]
    public string? BranchPincode { get; set; }
}

public class SetActiveRequestDto
{
    public bool IsActive { get; set; }
}
