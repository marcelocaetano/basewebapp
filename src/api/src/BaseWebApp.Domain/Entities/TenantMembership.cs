using BaseWebApp.Domain.Enums;
using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Domain.Entities;

public class TenantMembership : ITenantEntity, IAuditableEntity
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public Guid TenantId { get; set; }
    public TenantMembershipRole Role { get; set; } = TenantMembershipRole.Member;
    public TenantMembershipStatus Status { get; set; } = TenantMembershipStatus.Active;
    public string? Department { get; set; }
    public string? JobTitle { get; set; }
    public DateTime? JoinedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    public Person Person { get; set; } = null!;
    public Tenant Tenant { get; set; } = null!;
}
