using BaseWebApp.Domain.Enums;
using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Domain.Entities;

public class Tenant : IAuditableEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Identification { get; set; } = string.Empty;
    public TenantStatus Status { get; set; } = TenantStatus.Pending;
    public TenantPlan Plan { get; set; } = TenantPlan.Starter;
    public string? LimitsJson { get; set; }
    public string? UsageJson { get; set; }
    public string? CompanyJson { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public DateTime? DeactivatedAt { get; set; }
}
