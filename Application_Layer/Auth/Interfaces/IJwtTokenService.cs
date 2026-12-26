namespace Application_Layer.Auth.Interfaces;

public record TokenRequest(
    string UserId,
    string Email,
    string FullName,
    int? TenantId,
    int? BranchId,
    string RoleName,
    IReadOnlyCollection<string> Roles);

public record TokenResult(string Token, DateTime ExpiresAt);

public interface IJwtTokenService
{
    TokenResult GenerateToken(TokenRequest request);
}
