using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Infrastructure.Data;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Enums;

namespace BaseWebApp.Api.Controllers.Global;

[ApiController]
[Route("api/v1/tenants")]
public class TenantsController : ControllerBase
{
    private readonly BaseWebAppDbContext _db;
    public TenantsController(BaseWebAppDbContext db) => _db = db;
    
    [HttpGet("lookup")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicLookup([FromQuery] string identification)
    {
        if (string.IsNullOrWhiteSpace(identification))
            return BadRequest(new { message = "Identification is required" });
            
        var tenant = await _db.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Identification == identification.Trim().ToLower()
                && t.Status == TenantStatus.Active);
                
        if (tenant is null)
            return NotFound(new { message = $"Tenant '{identification}' not found" });
            
        return Ok(new { id = tenant.Id, name = tenant.Name, identification = tenant.Identification });
    }

    [HttpGet]
    [Authorize(Policy = "PlatformAdmin")]
    public async Task<IActionResult> GetAll()
    {
        var tenants = await _db.Tenants.AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
        return Ok(tenants.Select(t => new {
            id = t.Id,
            name = t.Name,
            identification = t.Identification,
            status = t.Status.ToString().ToLower(),
            plan = t.Plan.ToString().ToLower()
        }));
    }
}

