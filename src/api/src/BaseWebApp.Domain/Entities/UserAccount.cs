using BaseWebApp.Domain.Enums;
using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Domain.Entities;

public class UserAccount : IAuditableEntity
{
    public Guid Id { get; set; }
    public Guid PersonId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserAccountStatus Status { get; set; } = UserAccountStatus.Active;
    public string? RefreshTokenHash { get; set; }
    public DateTime? RefreshTokenExpiresAt { get; set; }
    public string? PasswordResetTokenHash { get; set; }
    public DateTime? PasswordResetTokenExpiresAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    public Person Person { get; set; } = null!;
}
