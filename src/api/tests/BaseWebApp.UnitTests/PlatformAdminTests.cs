using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Enums;
using BaseWebApp.Domain.Interfaces;
using BaseWebApp.Infrastructure.Data;
using Xunit;

namespace BaseWebApp.UnitTests;

public class PlatformAdminTests
{
    private class FakeTenantContext : ITenantContext
    {
        public Guid? TenantId { get; set; }
        public void SetTenantId(Guid tenantId) => TenantId = tenantId;
    }

    private BaseWebAppDbContext CreateDbContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<BaseWebAppDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;
        var tenantContext = new FakeTenantContext();
        return new BaseWebAppDbContext(options, tenantContext);
    }

    [Fact]
    public async Task CanAddAndRetrievePlatformAdminWithPerson()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var personId = Guid.NewGuid();
        var platformAdminId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var person = new Person
            {
                Id = personId,
                FirstName = "Admin",
                LastName = "User",
                Email = "admin@example.com"
            };

            var platformAdmin = new PlatformAdmin
            {
                Id = platformAdminId,
                PersonId = personId,
                Status = PlatformAdminStatus.Active,
                CreatedBy = "installer",
                Notes = "System Owner"
            };

            db.People.Add(person);
            db.PlatformAdmins.Add(platformAdmin);
            await db.SaveChangesAsync();
        }

        // Act & Assert
        using (var db = CreateDbContext(dbName))
        {
            var savedAdmin = await db.PlatformAdmins
                .Include(pa => pa.Person)
                .FirstOrDefaultAsync(pa => pa.Id == platformAdminId);

            Assert.NotNull(savedAdmin);
            Assert.Equal("installer", savedAdmin.CreatedBy);
            Assert.Equal(PlatformAdminStatus.Active, savedAdmin.Status);
            Assert.Equal("System Owner", savedAdmin.Notes);
            Assert.NotNull(savedAdmin.Person);
            Assert.Equal("Admin", savedAdmin.Person.FirstName);
            Assert.Equal("User", savedAdmin.Person.LastName);
            Assert.Equal("admin@example.com", savedAdmin.Person.Email);
            
            // Person should also reference PlatformAdmin
            var savedPerson = await db.People
                .Include(p => p.PlatformAdmin)
                .FirstOrDefaultAsync(p => p.Id == personId);
                
            Assert.NotNull(savedPerson);
            Assert.NotNull(savedPerson.PlatformAdmin);
            Assert.Equal(platformAdminId, savedPerson.PlatformAdmin.Id);
        }
    }

    [Fact]
    public async Task PlatformAdminShouldHaveAuditFieldsPopulated()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var personId = Guid.NewGuid();
        var platformAdminId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var person = new Person
            {
                Id = personId,
                FirstName = "Admin",
                LastName = "User",
                Email = "admin@example.com"
            };

            var platformAdmin = new PlatformAdmin
            {
                Id = platformAdminId,
                PersonId = personId,
                Status = PlatformAdminStatus.Active,
                CreatedBy = "installer"
            };

            db.People.Add(person);
            db.PlatformAdmins.Add(platformAdmin);
            await db.SaveChangesAsync();
        }

        // Assert
        using (var db = CreateDbContext(dbName))
        {
            var savedAdmin = await db.PlatformAdmins.FindAsync(platformAdminId);
            Assert.NotNull(savedAdmin);
            Assert.NotEqual(default, savedAdmin.CreatedAt);
            Assert.NotEqual(default, savedAdmin.UpdatedAt);
            // Tolerant check for execution time
            Assert.True((DateTime.UtcNow - savedAdmin.CreatedAt).TotalSeconds < 10);
            Assert.True((DateTime.UtcNow - savedAdmin.UpdatedAt).TotalSeconds < 10);
        }
    }

    [Fact]
    public async Task DeletingPersonShouldCascadeDeletePlatformAdmin()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var personId = Guid.NewGuid();
        var platformAdminId = Guid.NewGuid();

        using (var db = CreateDbContext(dbName))
        {
            var person = new Person
            {
                Id = personId,
                FirstName = "Admin",
                LastName = "User"
            };

            var platformAdmin = new PlatformAdmin
            {
                Id = platformAdminId,
                PersonId = personId,
                Status = PlatformAdminStatus.Active,
                CreatedBy = "installer"
            };

            db.People.Add(person);
            db.PlatformAdmins.Add(platformAdmin);
            await db.SaveChangesAsync();
        }

        // Act
        using (var db = CreateDbContext(dbName))
        {
            var person = await db.People
                .Include(p => p.PlatformAdmin)
                .FirstOrDefaultAsync(p => p.Id == personId);
            Assert.NotNull(person);
            db.People.Remove(person);
            await db.SaveChangesAsync();
        }

        // Assert
        using (var db = CreateDbContext(dbName))
        {
            var savedAdmin = await db.PlatformAdmins.FindAsync(platformAdminId);
            Assert.Null(savedAdmin);
        }
    }
}
