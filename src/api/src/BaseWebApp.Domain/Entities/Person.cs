using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Domain.Entities;

public class Person : IAuditableEntity
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    public UserAccount? UserAccount { get; set; }
    public PlatformAdmin? PlatformAdmin { get; set; }
    public ICollection<TenantMembership> Memberships { get; set; } = new List<TenantMembership>();
}
