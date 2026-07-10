using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Infrastructure.Data;
using BaseWebApp.Application.Interfaces;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Enums;

namespace BaseWebApp.Api.Controllers.Auth;

public record LoginRequest(string Email, string Password);

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly BaseWebAppDbContext _db;
    private readonly IJwtService _jwtService;
    public AuthController(BaseWebAppDbContext db, IJwtService jwtService)
    {
        _db = db;
        _jwtService = jwtService;
    }
    
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _db.UserAccounts
            .Include(u => u.Person)
            .ThenInclude(p => p.Memberships)
            .FirstOrDefaultAsync(u => u.Email == request.Email);
            
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Invalid email or password" });
            
        var membership = user.Person.Memberships.FirstOrDefault(m => m.Status == TenantMembershipStatus.Active);
        if (membership is null)
            return StatusCode(403, new { message = "User is not associated with any active tenant" });
            
        var token = _jwtService.GenerateAccessToken(user.Id, user.Email, membership.TenantId, membership.Role.ToString().ToLower(), false);
        var refreshToken = _jwtService.GenerateRefreshToken();
        
        user.RefreshTokenHash = BCrypt.Net.BCrypt.HashPassword(refreshToken);
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);
        user.LastLoginAt = DateTime.UtcNow;
        
        await _db.SaveChangesAsync();
        
        return Ok(new { token, refreshToken, tenantId = membership.TenantId });
    }
}
