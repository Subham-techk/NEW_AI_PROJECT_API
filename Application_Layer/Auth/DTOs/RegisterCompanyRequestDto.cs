using System.ComponentModel.DataAnnotations;

namespace Application_Layer.Auth.DTOs;

/// <summary>Signs up a new company together with its first administrator.</summary>
public class RegisterCompanyRequestDto
{
    // ---- Company ----
    [Required, StringLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>Short unique code for the company, e.g. "ACME". Generated from the name when left empty.</summary>
    [StringLength(20, MinimumLength = 2), RegularExpression("^[A-Za-z0-9_-]+$", ErrorMessage = "CompanyCode may contain only letters, digits, '-' and '_'.")]
    public string? CompanyCode { get; set; }

    [StringLength(50)]
    public string? BusinessType { get; set; }

    /// <summary>Company contact email. The administrator's email is used when left empty.</summary>
    [EmailAddress, StringLength(256)]
    public string? CompanyEmail { get; set; }

    /// <summary>Company contact number.</summary>
    [Phone, StringLength(20)]
    public string? Mobile { get; set; }

    [RegularExpression("^[0-9]{2}[A-Za-z]{5}[0-9]{4}[A-Za-z][1-9A-Za-z][Zz][0-9A-Za-z]$", ErrorMessage = "GST number is not a valid 15-character GSTIN.")]
    public string? GstNumber { get; set; }

    [RegularExpression("^[A-Za-z]{5}[0-9]{4}[A-Za-z]$", ErrorMessage = "PAN number is not a valid 10-character PAN.")]
    public string? PanNumber { get; set; }

    // ---- Address ----
    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? Country { get; set; }

    [StringLength(100)]
    public string? State { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(10)]
    public string? Pincode { get; set; }

    // ---- First administrator ----
    [Required, StringLength(150)]
    public string AdminFullName { get; set; } = string.Empty;

    /// <summary>The administrator's login email.</summary>
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class RegisterCompanyResponseDto
{
    public int TenantId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public string CompanyCode { get; set; } = string.Empty;

    public string AdminUserId { get; set; } = string.Empty;

    public string AdminEmail { get; set; } = string.Empty;
}
