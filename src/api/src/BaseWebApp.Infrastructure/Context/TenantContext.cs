using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Infrastructure.Context;

public class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;
}
