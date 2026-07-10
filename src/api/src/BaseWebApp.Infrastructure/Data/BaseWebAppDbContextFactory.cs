using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using BaseWebApp.Domain.Interfaces;

namespace BaseWebApp.Infrastructure.Data;

public class BaseWebAppDbContextFactory : IDesignTimeDbContextFactory<BaseWebAppDbContext>
{
    private class DummyTenantContext : ITenantContext
    {
        public Guid? TenantId => Guid.Empty;
        public void SetTenantId(Guid tenantId) { }
    }

    public BaseWebAppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BaseWebAppDbContext>();
        var connectionString = "Server=127.0.0.1;Port=3306;Database=basewebapp_db;User=root;Password=rootpassword;";
        optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
        
        return new BaseWebAppDbContext(optionsBuilder.Options, new DummyTenantContext());
    }
}
