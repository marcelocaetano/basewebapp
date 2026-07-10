using Microsoft.EntityFrameworkCore;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Infrastructure.Data;

public class BaseWebAppDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public BaseWebAppDbContext(DbContextOptions<BaseWebAppDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }
    
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<TenantSettings> TenantSettings => Set<TenantSettings>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<PlatformAdmin> PlatformAdmins => Set<PlatformAdmin>();
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Configure relationships
        modelBuilder.Entity<UserAccount>()
            .HasOne(u => u.Person)
            .WithOne(p => p.UserAccount)
            .HasForeignKey<UserAccount>(u => u.PersonId);
            
        modelBuilder.Entity<PlatformAdmin>(builder =>
        {
            builder.ToTable("PlatformAdmins");
            builder.HasKey(pa => pa.Id);
            builder.Property(pa => pa.CreatedBy).HasMaxLength(100).IsRequired();
            builder.Property(pa => pa.RevokedBy).HasMaxLength(100);

            builder.HasOne(pa => pa.Person)
                .WithOne(p => p.PlatformAdmin)
                .HasForeignKey<PlatformAdmin>(pa => pa.PersonId)
                .OnDelete(DeleteBehavior.Cascade);
        });
            
        modelBuilder.Entity<TenantMembership>()
            .HasOne(m => m.Person)
            .WithMany(p => p.Memberships)
            .HasForeignKey(m => m.PersonId);
            
        modelBuilder.Entity<TenantMembership>()
            .HasOne(m => m.Tenant)
            .WithMany()
            .HasForeignKey(m => m.TenantId);
            
        modelBuilder.Entity<TenantSettings>()
            .HasOne(s => s.Tenant)
            .WithMany()
            .HasForeignKey(s => s.TenantId);
            
        modelBuilder.Entity<Project>()
            .HasOne(p => p.Tenant)
            .WithMany()
            .HasForeignKey(p => p.TenantId);
        
        // Setup primary keys as strings (char(36)) for MySQL
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(Guid))
                {
                    property.SetColumnType("char(36)");
                }
            }
        }
        
        // Apply tenant query filters
        modelBuilder.Entity<TenantMembership>().HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<TenantSettings>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Project>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
    }
    
    public override int SaveChanges()
    {
        ApplyAuditAndTenantInfo();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditAndTenantInfo();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditAndTenantInfo()
    {
        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }
        
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty)
            {
                if (_tenantContext.TenantId.HasValue)
                    entry.Entity.TenantId = _tenantContext.TenantId.Value;
            }
        }
    }
}
