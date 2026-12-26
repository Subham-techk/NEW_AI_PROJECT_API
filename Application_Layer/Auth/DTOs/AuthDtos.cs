using System.ComponentModel.DataAnnotations;
using Application_Layer.Company;

namespace Application_Layer.Auth.DTOs;

/// <summary>Body of POST /api/auth/register: the company and its first administrator.</summary>
public class RegisterRequestDto
{
    [Required(ErrorMessage = "Company details are required.")]
    public CompanyProfileDto Company { get; set; } = new();

    [Required(ErrorMessage = "Admin details are required.")]
    public RegisterAdminDto Admin { get; set; } = new();
}

public class RegisterAdminDto
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Admin name is required."), StringLength(150)]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Admin email is required."), EmailAddress(ErrorMessage = "Admin email is not a valid email address."), StringLength(256)]
    public string Email { get; set; } = "";

    [StringLength(20)]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = "";
}

/// <summary>The signed-in user, same shape as <c>AuthUser</c> in the UI.</summary>
public class AuthUserDto
{
    public string Id { get; set; } = "";

    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";

    /// <summary>Admin, Dispatcher, Accountant or Driver.</summary>
    public string Role { get; set; } = "";

    /// <summary>For the Driver role: id of this person's record in /api/drivers (matched by mobile number). Empty otherwise.</summary>
    public string LinkedDriverId { get; set; } = "";

    public string CompanyId { get; set; } = "";
}

/// <summary>Response of POST /api/auth/login and POST /api/auth/register.</summary>
public class AuthResponseDto
{
    public string Token { get; set; } = "";

    public AuthUserDto User { get; set; } = new();
}
