using System.ComponentModel.DataAnnotations;
using Application_Layer.Common;

namespace Application_Layer.Users.DTOs;

public class UserDto
{
    public string UserId { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Mobile { get; set; }

    public int? TenantId { get; set; }

    public int? BranchId { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedDate { get; set; }

    public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>();
}

/// <summary>Body for a company admin adding a user to their own company.</summary>
public class CreateUserRequestDto
{
    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? Mobile { get; set; }

    [Required]
    public string Password { get; set; } = string.Empty;

    /// <summary>"TenantAdmin" or "User". Defaults to "User".</summary>
    public string Role { get; set; } = AppRoles.User;

    /// <summary>Optional branch of the caller's company the user works at.</summary>
    public int? BranchId { get; set; }
}
