using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Domain.Entities;

public class TenantSettings : ITenantEntity, IAuditableEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string SettingsJson { get; set; } = "{}";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    public Tenant Tenant { get; set; } = null!;
}
