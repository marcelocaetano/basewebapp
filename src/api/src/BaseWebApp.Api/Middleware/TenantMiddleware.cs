using BaseWebApp.Domain.Interfaces;
namespace BaseWebApp.Api.Middleware;
public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    public TenantMiddleware(RequestDelegate next) => _next = next;
    
    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        var tenantIdClaim = context.User.FindFirst("tenantId")?.Value;
        var headerTenantId = context.Request.Headers["X-Tenant-Id"].FirstOrDefault();
        var isPlatformAdmin = context.User.FindFirst("isPlatformAdmin")?.Value == "true";
        
        string? resolvedTenantId = isPlatformAdmin && !string.IsNullOrEmpty(headerTenantId)
            ? headerTenantId
            : tenantIdClaim;
            
        if (!string.IsNullOrEmpty(resolvedTenantId) && Guid.TryParse(resolvedTenantId, out var tenantGuid))
        {
            tenantContext.SetTenantId(tenantGuid);
        }
        await _next(context);
    }
}
