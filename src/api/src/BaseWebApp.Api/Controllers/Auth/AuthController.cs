using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Infrastructure.Data;
using BaseWebApp.Application.Interfaces;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Enums;
using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Api.Controllers.Auth;

public record LoginRequest(string Email, string Password);
public record RefreshRequest(string RefreshToken);

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly BaseWebAppDbContext _db;
    private readonly IJwtService _jwtService;
    private readonly ITenantContext _tenantContext;

    public AuthController(BaseWebAppDbContext db, IJwtService jwtService, ITenantContext tenantContext)
    {
        _db = db;
        _jwtService = jwtService;
        _tenantContext = tenantContext;
    }
    
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _db.UserAccounts
            .IgnoreQueryFilters()
            .Include(u => u.Person)
                .ThenInclude(p => p.Memberships)
            .Include(u => u.Person)
                .ThenInclude(p => p.PlatformAdmin)
            .FirstOrDefaultAsync(u => u.Email == request.Email);
            
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password" });
            
        TenantMembership? membership = null;
        if (_tenantContext.TenantId.HasValue)
        {
            membership = user.Person?.Memberships?.FirstOrDefault(m => 
                m.TenantId == _tenantContext.TenantId.Value && 
                m.Status == TenantMembershipStatus.Active);
        }
        else
        {
            membership = user.Person?.Memberships?.FirstOrDefault(m => 
                m.Status == TenantMembershipStatus.Active);
        }

        if (membership is null)
            return StatusCode(403, new { message = "User is not associated with any active tenant" });
            
        var isPlatformAdmin = user.Person?.PlatformAdmin?.Status == PlatformAdminStatus.Active;
        var token = _jwtService.GenerateAccessToken(user.Id, user.Email, membership.TenantId, membership.Role.ToString().ToLower(), isPlatformAdmin);
        var refreshToken = _jwtService.GenerateRefreshToken();
        
        user.RefreshTokenHash = ComputeSha256Hash(refreshToken);
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);
        user.LastLoginAt = DateTime.UtcNow;
        
        await _db.SaveChangesAsync();
        
        return Ok(new { token, refreshToken, tenantId = membership.TenantId });
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        if (request is null || string.IsNullOrEmpty(request.RefreshToken))
            return BadRequest(new { message = "Refresh token is required" });

        var hashedRefreshToken = ComputeSha256Hash(request.RefreshToken);
        
        var user = await _db.UserAccounts
            .IgnoreQueryFilters()
            .Include(u => u.Person)
                .ThenInclude(p => p.Memberships)
            .Include(u => u.Person)
                .ThenInclude(p => p.PlatformAdmin)
            .FirstOrDefaultAsync(u => u.RefreshTokenHash == hashedRefreshToken);

        if (user is null || user.RefreshTokenExpiresAt is null || user.RefreshTokenExpiresAt < DateTime.UtcNow)
            return Unauthorized(new { message = "Invalid or expired refresh token" });

        TenantMembership? membership = null;
        if (_tenantContext.TenantId.HasValue)
        {
            membership = user.Person?.Memberships?.FirstOrDefault(m => 
                m.TenantId == _tenantContext.TenantId.Value && 
                m.Status == TenantMembershipStatus.Active);
        }
        else
        {
            membership = user.Person?.Memberships?.FirstOrDefault(m => 
                m.Status == TenantMembershipStatus.Active);
        }

        if (membership is null)
            return StatusCode(403, new { message = "User is not associated with any active tenant" });

        var isPlatformAdmin = user.Person?.PlatformAdmin?.Status == PlatformAdminStatus.Active;
        var token = _jwtService.GenerateAccessToken(user.Id, user.Email, membership.TenantId, membership.Role.ToString().ToLower(), isPlatformAdmin);
        var refreshToken = _jwtService.GenerateRefreshToken();

        user.RefreshTokenHash = ComputeSha256Hash(refreshToken);
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);

        await _db.SaveChangesAsync();

        return Ok(new { token, refreshToken, tenantId = membership.TenantId });
    }

    private string ComputeSha256Hash(string rawData)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawData));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
