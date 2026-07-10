using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Infrastructure.Data;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Enums;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BaseWebApp.Api.Controllers.Global;

public record GrantPlatformAdminRequest(Guid UserId, string? Notes);
public record AddPlatformAdminMembershipRequest(Guid TenantId, string Role);

[ApiController]
[Route("api/v1/platform-admins")]
[Authorize(Policy = "PlatformAdmin")]
public class PlatformAdminsController : ControllerBase
{
    private readonly BaseWebAppDbContext _db;
    public PlatformAdminsController(BaseWebAppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var admins = await _db.PlatformAdmins
            .Include(pa => pa.Person)
            .ToListAsync();

        return Ok(admins.Select(pa => new {
            id = pa.Id,
            personId = pa.PersonId,
            status = pa.Status.ToString().ToLower(),
            createdBy = pa.CreatedBy,
            createdAt = pa.CreatedAt,
            revokedBy = pa.RevokedBy,
            revokedAt = pa.RevokedAt,
            notes = pa.Notes,
            firstName = pa.Person?.FirstName,
            lastName = pa.Person?.LastName,
            email = pa.Person?.Email
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Grant([FromBody] GrantPlatformAdminRequest request)
    {
        if (request == null)
            return BadRequest(new { message = "Request body is required" });

        var user = await _db.UserAccounts
            .IgnoreQueryFilters()
            .Include(u => u.Person)
                .ThenInclude(p => p.PlatformAdmin)
            .FirstOrDefaultAsync(u => u.Id == request.UserId);

        if (user == null)
            return NotFound(new { message = "User not found" });

        var person = user.Person;
        if (person == null)
            return NotFound(new { message = "Person associated with user not found" });

        var currentAdminEmail = User.FindFirst("email")?.Value ?? "System";

        if (person.PlatformAdmin != null)
        {
            if (person.PlatformAdmin.Status == PlatformAdminStatus.Active)
            {
                return BadRequest(new { message = "User is already an active platform administrator" });
            }

            person.PlatformAdmin.Status = PlatformAdminStatus.Active;
            person.PlatformAdmin.CreatedBy = currentAdminEmail;
            person.PlatformAdmin.CreatedAt = DateTime.UtcNow;
            person.PlatformAdmin.RevokedBy = null;
            person.PlatformAdmin.RevokedAt = null;
            person.PlatformAdmin.Notes = request.Notes;
            person.PlatformAdmin.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            var platformAdmin = new PlatformAdmin
            {
                Id = Guid.NewGuid(),
                PersonId = person.Id,
                Status = PlatformAdminStatus.Active,
                CreatedBy = currentAdminEmail,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _db.PlatformAdmins.Add(platformAdmin);
        }

        await _db.SaveChangesAsync();
        return Ok(new { message = "Platform admin access granted successfully" });
    }

    [HttpPost("{id:guid}/revoke")]
    public async Task<IActionResult> Revoke(Guid id)
    {
        var platformAdmin = await _db.PlatformAdmins
            .FirstOrDefaultAsync(pa => pa.Id == id);

        if (platformAdmin == null)
            return NotFound(new { message = "Platform admin not found" });

        if (platformAdmin.Status == PlatformAdminStatus.Revoked)
        {
            return BadRequest(new { message = "Platform admin access is already revoked" });
        }

        var currentUserIdStr = User.FindFirst("sub")?.Value;
        if (Guid.TryParse(currentUserIdStr, out var currentUserId))
        {
            var currentUserAccount = await _db.UserAccounts
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == currentUserId);
            if (currentUserAccount != null && platformAdmin.PersonId == currentUserAccount.PersonId)
            {
                return BadRequest(new { message = "Cannot revoke your own platform admin status" });
            }
        }

        var currentAdminEmail = User.FindFirst("email")?.Value ?? "System";

        platformAdmin.Status = PlatformAdminStatus.Revoked;
        platformAdmin.RevokedBy = currentAdminEmail;
        platformAdmin.RevokedAt = DateTime.UtcNow;
        platformAdmin.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(new { message = "Platform admin access revoked successfully" });
    }

    [HttpGet("{id:guid}/memberships")]
    public async Task<IActionResult> GetMemberships(Guid id)
    {
        var platformAdmin = await _db.PlatformAdmins
            .FirstOrDefaultAsync(pa => pa.Id == id);

        if (platformAdmin == null)
            return NotFound(new { message = "Platform admin not found" });

        var memberships = await _db.TenantMemberships
            .IgnoreQueryFilters()
            .Include(m => m.Tenant)
            .Where(m => m.PersonId == platformAdmin.PersonId)
            .ToListAsync();

        return Ok(memberships.Select(m => new {
            id = m.Id,
            tenantId = m.TenantId,
            tenantName = m.Tenant?.Name,
            role = m.Role.ToString().ToLower(),
            status = m.Status.ToString().ToLower(),
            joinedAt = m.JoinedAt,
            createdAt = m.CreatedAt
        }));
    }

    [HttpPost("{id:guid}/memberships")]
    public async Task<IActionResult> AddMembership(Guid id, [FromBody] AddPlatformAdminMembershipRequest request)
    {
        if (request == null)
            return BadRequest(new { message = "Request body is required" });

        var platformAdmin = await _db.PlatformAdmins
            .FirstOrDefaultAsync(pa => pa.Id == id);

        if (platformAdmin == null)
            return NotFound(new { message = "Platform admin not found" });

        var tenant = await _db.Tenants
            .FirstOrDefaultAsync(t => t.Id == request.TenantId);

        if (tenant == null)
            return NotFound(new { message = "Tenant not found" });

        if (!Enum.TryParse<TenantMembershipRole>(request.Role, true, out var role))
        {
            return BadRequest(new { message = "Invalid role" });
        }

        var existingMembership = await _db.TenantMemberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.PersonId == platformAdmin.PersonId && m.TenantId == request.TenantId);

        if (existingMembership != null)
        {
            if (existingMembership.Status == TenantMembershipStatus.Active)
            {
                return BadRequest(new { message = "User is already an active member of this tenant" });
            }

            existingMembership.Status = TenantMembershipStatus.Active;
            existingMembership.Role = role;
            existingMembership.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            var membership = new TenantMembership
            {
                Id = Guid.NewGuid(),
                PersonId = platformAdmin.PersonId,
                TenantId = request.TenantId,
                Role = role,
                Status = TenantMembershipStatus.Active,
                JoinedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _db.TenantMemberships.Add(membership);
        }

        await _db.SaveChangesAsync();
        return Ok(new { message = "Membership added successfully" });
    }

    [HttpDelete("{id:guid}/memberships/{membershipId:guid}")]
    public async Task<IActionResult> RemoveMembership(Guid id, Guid membershipId)
    {
        var platformAdmin = await _db.PlatformAdmins
            .FirstOrDefaultAsync(pa => pa.Id == id);

        if (platformAdmin == null)
            return NotFound(new { message = "Platform admin not found" });

        var membership = await _db.TenantMemberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.Id == membershipId);

        if (membership == null)
            return NotFound(new { message = "Membership not found" });

        if (membership.PersonId != platformAdmin.PersonId)
        {
            return BadRequest(new { message = "Membership does not belong to this platform admin" });
        }

        _db.TenantMemberships.Remove(membership);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
