using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using BaseWebApp.Application.Interfaces;
namespace BaseWebApp.Infrastructure.Services;
public class JwtService : IJwtService
{
    private readonly string _secret = "SuperSecretKeyMustBe32BytesLong!!!"; // For local testing, configure properly in Program.cs
    public string GenerateAccessToken(Guid userId, string email, Guid tenantId, string role, bool isPlatformAdmin)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim("tenantId", tenantId.ToString()),
            new Claim("role", role),
            new Claim("isPlatformAdmin", isPlatformAdmin.ToString().ToLower())
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "basewebapp",
            audience: "basewebapp",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(60),
            signingCredentials: creds
        );
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
}
