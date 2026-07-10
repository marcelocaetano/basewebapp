using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Api.Controllers.Global;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Interfaces;
using BaseWebApp.Domain.Enums;
using BaseWebApp.Infrastructure.Data;
using Xunit;

namespace BaseWebApp.UnitTests;

public class ControllersTests
{
    private class FakeTenantContext : ITenantContext
    {
        public Guid? TenantId { get; set; }
        public void SetTenantId(Guid tenantId) => TenantId = tenantId;
    }

    private BaseWebAppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<BaseWebAppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var tenantContext = new FakeTenantContext();
        return new BaseWebAppDbContext(options, tenantContext);
    }

    private void SetupControllerContext(ControllerBase controller, string email, string? sub = null)
    {
        var claims = new List<Claim> { new Claim("email", email) };
        if (sub != null)
        {
            claims.Add(new Claim("sub", sub));
        }
        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var claimsPrincipal = new ClaimsPrincipal(identity);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = claimsPrincipal }
        };
    }

    [Fact]
    public async Task PlatformAdmins_GetAll_ReturnsAllAdmins()
    {
        // Arrange
        var db = CreateDbContext();
        var person1 = new Person { Id = Guid.NewGuid(), FirstName = "Ad", LastName = "Min", Email = "a@a.com" };
        var admin1 = new PlatformAdmin { Id = Guid.NewGuid(), PersonId = person1.Id, Status = PlatformAdminStatus.Active, CreatedBy = "Sys" };
        db.People.Add(person1);
        db.PlatformAdmins.Add(admin1);
        await db.SaveChangesAsync();

        var controller = new PlatformAdminsController(db);

        // Act
        var result = await controller.GetAll();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value);
        Assert.Single(list);
    }

    [Fact]
    public async Task PlatformAdmins_Grant_PromotesUser()
    {
        // Arrange
        var db = CreateDbContext();
        var person = new Person { Id = Guid.NewGuid(), FirstName = "User", LastName = "One", Email = "u@u.com" };
        var user = new UserAccount { Id = Guid.NewGuid(), PersonId = person.Id, Username = "user1", Email = "u@u.com", Status = UserAccountStatus.Active, PasswordHash = "hash" };
        db.People.Add(person);
        db.UserAccounts.Add(user);
        await db.SaveChangesAsync();

        var controller = new PlatformAdminsController(db);
        SetupControllerContext(controller, "admin@basewebapp.com");

        var request = new GrantPlatformAdminRequest(user.Id, "Super user");

        // Act
        var result = await controller.Grant(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var createdAdmin = await db.PlatformAdmins.FirstOrDefaultAsync(pa => pa.PersonId == person.Id);
        Assert.NotNull(createdAdmin);
        Assert.Equal(PlatformAdminStatus.Active, createdAdmin.Status);
        Assert.Equal("admin@basewebapp.com", createdAdmin.CreatedBy);
        Assert.Equal("Super user", createdAdmin.Notes);
    }

    [Fact]
    public async Task PlatformAdmins_Revoke_RevokesAccess()
    {
        // Arrange
        var db = CreateDbContext();
        var person = new Person { Id = Guid.NewGuid(), FirstName = "User", LastName = "One", Email = "u@u.com" };
        var admin = new PlatformAdmin { Id = Guid.NewGuid(), PersonId = person.Id, Status = PlatformAdminStatus.Active, CreatedBy = "Sys" };
        db.People.Add(person);
        db.PlatformAdmins.Add(admin);
        await db.SaveChangesAsync();

        var controller = new PlatformAdminsController(db);
        SetupControllerContext(controller, "revoker@basewebapp.com");

        // Act
        var result = await controller.Revoke(admin.Id);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var updated = await db.PlatformAdmins.FindAsync(admin.Id);
        Assert.NotNull(updated);
        Assert.Equal(PlatformAdminStatus.Revoked, updated.Status);
        Assert.Equal("revoker@basewebapp.com", updated.RevokedBy);
        Assert.NotNull(updated.RevokedAt);
    }

    [Fact]
    public async Task PlatformAdmins_Revoke_SelfRevoke_ReturnsBadRequest()
    {
        // Arrange
        var db = CreateDbContext();
        var person = new Person { Id = Guid.NewGuid(), FirstName = "Admin", LastName = "User", Email = "admin@basewebapp.com" };
        var user = new UserAccount { Id = Guid.NewGuid(), PersonId = person.Id, Username = "admin", Email = "admin@basewebapp.com", Status = UserAccountStatus.Active, PasswordHash = "hash" };
        var admin = new PlatformAdmin { Id = Guid.NewGuid(), PersonId = person.Id, Status = PlatformAdminStatus.Active, CreatedBy = "Sys" };
        db.People.Add(person);
        db.UserAccounts.Add(user);
        db.PlatformAdmins.Add(admin);
        await db.SaveChangesAsync();

        var controller = new PlatformAdminsController(db);
        SetupControllerContext(controller, "admin@basewebapp.com", user.Id.ToString());

        // Act
        var result = await controller.Revoke(admin.Id);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
        
        // Assert status in database didn't change
        var updated = await db.PlatformAdmins.FindAsync(admin.Id);
        Assert.NotNull(updated);
        Assert.Equal(PlatformAdminStatus.Active, updated.Status);
    }

    [Fact]
    public async Task PlatformAdmins_Memberships_CanAddGetAndRemove()
    {
        // Arrange
        var db = CreateDbContext();
        var tenant = new Tenant { Id = Guid.NewGuid(), Name = "Acme", Identification = "acme.local", Status = TenantStatus.Active };
        var person = new Person { Id = Guid.NewGuid(), FirstName = "Ad", LastName = "Min" };
        var admin = new PlatformAdmin { Id = Guid.NewGuid(), PersonId = person.Id, Status = PlatformAdminStatus.Active, CreatedBy = "Sys" };
        db.Tenants.Add(tenant);
        db.People.Add(person);
        db.PlatformAdmins.Add(admin);
        await db.SaveChangesAsync();

        var controller = new PlatformAdminsController(db);

        // 1. Add Membership
        var addResult = await controller.AddMembership(admin.Id, new AddPlatformAdminMembershipRequest(tenant.Id, "Admin"));
        Assert.IsType<OkObjectResult>(addResult);

        var membership = await db.TenantMemberships.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.PersonId == person.Id && m.TenantId == tenant.Id);
        Assert.NotNull(membership);
        Assert.Equal(TenantMembershipRole.Admin, membership.Role);

        // 2. Get Memberships
        var getResult = await controller.GetMemberships(admin.Id);
        var okGetResult = Assert.IsType<OkObjectResult>(getResult);
        var membershipsList = Assert.IsAssignableFrom<IEnumerable<object>>(okGetResult.Value);
        Assert.Single(membershipsList);

        // 3. Remove Membership
        var deleteResult = await controller.RemoveMembership(admin.Id, membership.Id);
        Assert.IsType<NoContentResult>(deleteResult);

        var deletedMembership = await db.TenantMemberships.IgnoreQueryFilters().FirstOrDefaultAsync(m => m.Id == membership.Id);
        Assert.Null(deletedMembership);
    }

    [Fact]
    public async Task Users_GetAll_ReturnsNonPlatformAdminUsersOnly()
    {
        // Arrange
        var db = CreateDbContext();
        var person1 = new Person { Id = Guid.NewGuid(), FirstName = "Plain", LastName = "User", Email = "p@p.com" };
        var user1 = new UserAccount { Id = Guid.NewGuid(), PersonId = person1.Id, Username = "plain", Email = "p@p.com", Status = UserAccountStatus.Active, PasswordHash = "hash" };

        var person2 = new Person { Id = Guid.NewGuid(), FirstName = "Admin", LastName = "User", Email = "a@a.com" };
        var user2 = new UserAccount { Id = Guid.NewGuid(), PersonId = person2.Id, Username = "admin", Email = "a@a.com", Status = UserAccountStatus.Active, PasswordHash = "hash" };
        var platformAdmin = new PlatformAdmin { Id = Guid.NewGuid(), PersonId = person2.Id, Status = PlatformAdminStatus.Active, CreatedBy = "Sys" };

        db.People.AddRange(person1, person2);
        db.UserAccounts.AddRange(user1, user2);
        db.PlatformAdmins.Add(platformAdmin);
        await db.SaveChangesAsync();

        var controller = new UsersController(db);

        // Act
        var result = await controller.GetAll();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value).ToList();
        Assert.Single(list);
        
        var firstUser = list.First();
        var idProp = firstUser.GetType().GetProperty("id")?.GetValue(firstUser) as Guid?;
        Assert.Equal(user1.Id, idProp);
    }

    [Fact]
    public async Task Tenants_GetAll_ReturnsAllTenantsOrderedByCreatedAt()
    {
        // Arrange
        var db = CreateDbContext();
        var tenant1 = new Tenant { Id = Guid.NewGuid(), Name = "First", Identification = "first", Status = TenantStatus.Active, Plan = TenantPlan.Starter };
        var tenant2 = new Tenant { Id = Guid.NewGuid(), Name = "Second", Identification = "second", Status = TenantStatus.Active, Plan = TenantPlan.Professional };

        db.Tenants.AddRange(tenant1, tenant2);
        await db.SaveChangesAsync();

        tenant1.CreatedAt = DateTime.UtcNow.AddMinutes(-10);
        tenant2.CreatedAt = DateTime.UtcNow;
        db.Entry(tenant1).State = EntityState.Modified;
        db.Entry(tenant2).State = EntityState.Modified;
        await db.SaveChangesAsync();

        var controller = new TenantsController(db);

        // Act
        var result = await controller.GetAll();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var list = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value).ToList();
        Assert.Equal(2, list.Count);

        // Ordered by descending CreatedAt, so second should be first
        var firstInList = list[0];
        var secondInList = list[1];

        var name1 = firstInList.GetType().GetProperty("name")?.GetValue(firstInList) as string;
        var name2 = secondInList.GetType().GetProperty("name")?.GetValue(secondInList) as string;

        Assert.Equal("Second", name1);
        Assert.Equal("First", name2);
    }
}
