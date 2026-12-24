using System.ComponentModel.DataAnnotations;

namespace Infrastructure_Layer.Identity;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    private const string KeyHelp = "Jwt:Key is missing or shorter than 32 characters. Set it in appsettings.Development.json, user-secrets or the Jwt__Key environment variable.";

    /// <summary>Signing secret. Keep it out of source control (appsettings.Development.json, user-secrets or an environment variable).</summary>
    [Required(ErrorMessage = KeyHelp), MinLength(32, ErrorMessage = KeyHelp)]
    public string Key { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    [Range(1, 1440)]
    public int ExpiryMinutes { get; set; } = 120;
}
