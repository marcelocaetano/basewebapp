using System;
using BaseWebApp.Domain.Enums;
using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Domain.Entities;

public class PlatformAdmin : IAuditableEntity
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public PlatformAdminStatus Status { get; set; } = PlatformAdminStatus.Active;
    public string CreatedBy { get; set; } = string.Empty;
    public string? RevokedBy { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? Notes { get; set; }
    
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Person Person { get; set; } = null!;
}
