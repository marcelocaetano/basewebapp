using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Domain.Interfaces;
using BaseWebApp.Infrastructure.Data;

namespace BaseWebApp.Api.Middleware;

public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    public TenantMiddleware(RequestDelegate next) => _next = next;
    
    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext, BaseWebAppDbContext dbContext)
    {
        var tenantIdClaim = context.User.FindFirst("tenantId")?.Value;
        var headerTenantId = context.Request.Headers["X-Tenant-Id"].FirstOrDefault();
        var isPlatformAdmin = context.User.FindFirst("isPlatformAdmin")?.Value == "true";
        
        string? resolvedTenantId = isPlatformAdmin && !string.IsNullOrEmpty(headerTenantId)
            ? headerTenantId
            : tenantIdClaim;
            
        Guid? tenantGuid = null;
        if (!string.IsNullOrEmpty(resolvedTenantId) && Guid.TryParse(resolvedTenantId, out var parsedGuid))
        {
            tenantGuid = parsedGuid;
        }

        if (tenantGuid.HasValue)
        {
            tenantContext.SetTenantId(tenantGuid.Value);
        }
        else
        {
            var host = context.Request.Host.Host;
            if (!string.IsNullOrEmpty(host) && 
                !string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) && 
                host != "127.0.0.1" &&
                host != "[::1]" &&
                host != "::1")
            {
                var tenant = await dbContext.Tenants
                    .FirstOrDefaultAsync(t => t.Identification == host);
                if (tenant != null)
                {
                    tenantContext.SetTenantId(tenant.Id);
                }
            }
        }

        await _next(context);
    }
}

