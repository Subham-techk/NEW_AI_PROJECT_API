using System.ComponentModel.DataAnnotations;

namespace Application_Layer.Users.DTOs;

/// <summary>A staff member, same shape as <c>ErpUser</c> in the UI.</summary>
public class UserDto
{
    /// <summary>Made by the UI for new users (e.g. "USE-my4ahx4mti130").</summary>
    public string Id { get; set; } = "";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Name is required."), StringLength(150)]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Email is required."), EmailAddress(ErrorMessage = "Email is not a valid email address."), StringLength(256)]
    public string Email { get; set; } = "";

    [StringLength(20)]
    public string Phone { get; set; } = "";

    /// <summary>Admin, Dispatcher, Accountant or Driver.</summary>
    public string Role { get; set; } = "";

    /// <summary>Id of a branch of the same company (as in /api/branches), or empty.</summary>
    public string BranchId { get; set; } = "";

    /// <summary>Active or Inactive. An inactive user cannot sign in.</summary>
    public string Status { get; set; } = "Active";
}

/// <summary>Body of POST and PUT /api/users. The UI does not send a password; see <see cref="SetPasswordRequestDto"/>.</summary>
public class SaveUserRequestDto : UserDto
{
    /// <summary>Optional. When given, the user can sign in with it straight away.</summary>
    public string? Password { get; set; }
}

public class SetPasswordRequestDto
{
    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = "";
}
