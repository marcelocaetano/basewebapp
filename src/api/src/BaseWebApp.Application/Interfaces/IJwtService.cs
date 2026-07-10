namespace BaseWebApp.Application.Interfaces;
public interface IJwtService
{
    string GenerateAccessToken(Guid userId, string email, Guid tenantId, string role, bool isPlatformAdmin);
    string GenerateRefreshToken();
}
