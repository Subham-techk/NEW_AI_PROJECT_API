using Application_Layer.Auth.Interfaces;
using Application_Layer.Common;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Infrastructure_Layer.Identity;

public class JwtTokenService : IJwtTokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    public TokenResult GenerateToken(TokenRequest request)
    {
        var claims = new List<Claim>
        {
            new(AppClaims.UserId, request.UserId),
            new(AppClaims.Email, request.Email),
            new(AppClaims.Name, request.FullName),
            new(AppClaims.RoleName, request.RoleName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (request.TenantId is int tenantId)
            claims.Add(new Claim(AppClaims.TenantId, tenantId.ToString()));

        if (request.BranchId is int branchId)
            claims.Add(new Claim(AppClaims.BranchId, branchId.ToString()));

        claims.AddRange(request.Roles.Select(role => new Claim(AppClaims.Role, role)));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key)),
            SecurityAlgorithms.HmacSha256);

        var expiresAt = DateTime.UtcNow.AddMinutes(_settings.ExpiryMinutes);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new TokenResult(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
