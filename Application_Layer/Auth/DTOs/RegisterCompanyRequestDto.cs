using System.ComponentModel.DataAnnotations;

namespace Application_Layer.Auth.DTOs;

/// <summary>Signs up a new company together with its first administrator.</summary>
public class RegisterCompanyRequestDto
{
    [Required, StringLength(200)]
    public string CompanyName { get; set; } = string.Empty;

    /// <summary>Short unique code for the company, e.g. "ACME".</summary>
    [Required, StringLength(20, MinimumLength = 2), RegularExpression("^[A-Za-z0-9_-]+$", ErrorMessage = "CompanyCode may contain only letters, digits, '-' and '_'.")]
    public string CompanyCode { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string AdminFullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Mobile { get; set; }

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class RegisterCompanyResponseDto
{
    public int TenantId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public string CompanyCode { get; set; } = string.Empty;

    public string AdminUserId { get; set; } = string.Empty;
}
