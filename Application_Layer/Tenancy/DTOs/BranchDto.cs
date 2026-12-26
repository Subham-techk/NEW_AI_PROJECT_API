using System.ComponentModel.DataAnnotations;

namespace Application_Layer.Tenancy.DTOs;

/// <summary>
/// A branch, same shape as <c>Branch</c> in the UI. There is deliberately no company field: it comes from the token.
/// </summary>
public class BranchDto
{
    /// <summary>Made by the UI (e.g. "BRA-my4ahx4mti130"). Bookings, LRs and users refer to it.</summary>
    public string Id { get; set; } = "";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Branch code is required."), StringLength(20)]
    public string Code { get; set; } = "";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Branch name is required."), StringLength(150)]
    public string Name { get; set; } = "";

    [StringLength(50)]
    public string Type { get; set; } = "";

    [StringLength(500)]
    public string Address { get; set; } = "";

    [StringLength(100)]
    public string City { get; set; } = "";

    [StringLength(100)]
    public string State { get; set; } = "";

    [StringLength(10)]
    public string Pincode { get; set; } = "";

    [StringLength(15)]
    public string Gstin { get; set; } = "";

    [StringLength(150)]
    public string Manager { get; set; } = "";

    [StringLength(20)]
    public string Phone { get; set; } = "";

    /// <summary>Active or Inactive.</summary>
    public string Status { get; set; } = "Active";
}
