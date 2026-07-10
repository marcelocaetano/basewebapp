using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using BaseWebApp.Api.Middleware;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Interfaces;
using BaseWebApp.Domain.Enums;
using BaseWebApp.Infrastructure.Data;
using BaseWebApp.Infrastructure.Services;
using Xunit;

namespace BaseWebApp.UnitTests;

public class AuthTests
{
    [Fact]
    public void GenerateAccessToken_ShouldGenerateValidTokenWithCorrectClaims()
    {
        // Arrange
        var jwtService = new JwtService();
        var userId = Guid.NewGuid();
        var email = "user@basewebapp.local";
        var tenantId = Guid.NewGuid();
        var role = "admin";
        var isPlatformAdmin = true;

        // Act
        var tokenString = jwtService.GenerateAccessToken(userId, email, tenantId, role, isPlatformAdmin);

        // Assert
        Assert.NotNull(tokenString);
        Assert.NotEmpty(tokenString);

        var tokenHandler = new JwtSecurityTokenHandler();
        Assert.True(tokenHandler.CanReadToken(tokenString));

        var jwtToken = tokenHandler.ReadJwtToken(tokenString);
        
        Assert.Equal("basewebapp", jwtToken.Issuer);
        Assert.Equal("basewebapp", jwtToken.Audiences.FirstOrDefault());

        var subClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub)?.Value;
        var emailClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Email)?.Value;
        var tenantIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "tenantId")?.Value;
        var roleClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "role")?.Value;
        var isPlatformAdminClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "isPlatformAdmin")?.Value;

        Assert.Equal(userId.ToString(), subClaim);
        Assert.Equal(email, emailClaim);
        Assert.Equal(tenantId.ToString(), tenantIdClaim);
        Assert.Equal(role, roleClaim);
        Assert.Equal("true", isPlatformAdminClaim);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldGenerateRandomString()
    {
        // Arrange
        var jwtService = new JwtService();

        // Act
        var token1 = jwtService.GenerateRefreshToken();
        var token2 = jwtService.GenerateRefreshToken();

        // Assert
        Assert.NotNull(token1);
        Assert.NotEmpty(token1);
        Assert.NotNull(token2);
        Assert.NotEmpty(token2);
        Assert.NotEqual(token1, token2);
    }

    [Fact]
    public async Task InvokeAsync_ShouldResolveTenantIdFromJwtClaim()
    {
        // Arrange
        var dbContext = CreateDbContext();
        var tenantContext = new FakeTenantContext();
        var middleware = new TenantMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        var tenantId = Guid.NewGuid();
        
        var claims = new[] 
        { 
            new Claim("tenantId", tenantId.ToString()),
            new Claim("isPlatformAdmin", "false")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        context.User = new ClaimsPrincipal(identity);

        // Act
        await middleware.InvokeAsync(context, tenantContext, dbContext);

        // Assert
        Assert.Equal(tenantId, tenantContext.TenantId);
    }

    [Fact]
    public async Task InvokeAsync_ShouldResolveTenantIdFromHeader_WhenUserIsPlatformAdmin()
    {
        // Arrange
        var dbContext = CreateDbContext();
        var tenantContext = new FakeTenantContext();
        var middleware = new TenantMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        var tenantIdFromClaim = Guid.NewGuid();
        var tenantIdFromHeader = Guid.NewGuid();

        var claims = new[] 
        { 
            new Claim("tenantId", tenantIdFromClaim.ToString()),
            new Claim("isPlatformAdmin", "true") 
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        context.User = new ClaimsPrincipal(identity);
        context.Request.Headers["X-Tenant-Id"] = tenantIdFromHeader.ToString();

        // Act
        await middleware.InvokeAsync(context, tenantContext, dbContext);

        // Assert
        Assert.Equal(tenantIdFromHeader, tenantContext.TenantId);
    }

    [Fact]
    public async Task InvokeAsync_ShouldResolveTenantIdFromClaim_WhenUserIsNotPlatformAdmin_EvenIfHeaderIsPresent()
    {
        // Arrange
        var dbContext = CreateDbContext();
        var tenantContext = new FakeTenantContext();
        var middleware = new TenantMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        var tenantIdFromClaim = Guid.NewGuid();
        var tenantIdFromHeader = Guid.NewGuid();

        var claims = new[] 
        { 
            new Claim("tenantId", tenantIdFromClaim.ToString()),
            new Claim("isPlatformAdmin", "false") 
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        context.User = new ClaimsPrincipal(identity);
        context.Request.Headers["X-Tenant-Id"] = tenantIdFromHeader.ToString();

        // Act
        await middleware.InvokeAsync(context, tenantContext, dbContext);

        // Assert
        Assert.Equal(tenantIdFromClaim, tenantContext.TenantId);
    }

    [Fact]
    public async Task InvokeAsync_ShouldResolveTenantIdFromHostHeader_WhenNoJwtResolvedAndTenantExists()
    {
        // Arrange
        var dbContext = CreateDbContext();
        
        var targetTenantId = Guid.NewGuid();
        var tenantIdentification = "company.basewebapp.local";
        var tenant = new Tenant
        {
            Id = targetTenantId,
            Name = "Company Inc",
            Identification = tenantIdentification,
            Status = BaseWebApp.Domain.Enums.TenantStatus.Active
        };
        dbContext.Tenants.Add(tenant);
        await dbContext.SaveChangesAsync();

        var tenantContext = new FakeTenantContext();
        var middleware = new TenantMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        context.Request.Host = new HostString(tenantIdentification);

        // Act
        await middleware.InvokeAsync(context, tenantContext, dbContext);

        // Assert
        Assert.Equal(targetTenantId, tenantContext.TenantId);
    }

    [Fact]
    public async Task InvokeAsync_ShouldNotResolveTenantFromHostHeader_WhenHostIsLocalhostOrLoopback()
    {
        // Arrange
        var dbContext = CreateDbContext();
        
        var localhostTenantId = Guid.NewGuid();
        var tenant1 = new Tenant
        {
            Id = localhostTenantId,
            Name = "Localhost Tenant",
            Identification = "localhost",
            Status = BaseWebApp.Domain.Enums.TenantStatus.Active
        };
        var loopbackTenantId = Guid.NewGuid();
        var tenant2 = new Tenant
        {
            Id = loopbackTenantId,
            Name = "Loopback Tenant",
            Identification = "127.0.0.1",
            Status = BaseWebApp.Domain.Enums.TenantStatus.Active
        };
        dbContext.Tenants.AddRange(tenant1, tenant2);
        await dbContext.SaveChangesAsync();

        var middleware = new TenantMiddleware((innerContext) => Task.CompletedTask);

        // Test localhost
        {
            var tenantContext = new FakeTenantContext();
            var context = new DefaultHttpContext();
            context.Request.Host = new HostString("localhost");

            await middleware.InvokeAsync(context, tenantContext, dbContext);
            Assert.Null(tenantContext.TenantId);
        }

        // Test 127.0.0.1
        {
            var tenantContext = new FakeTenantContext();
            var context = new DefaultHttpContext();
            context.Request.Host = new HostString("127.0.0.1");

            await middleware.InvokeAsync(context, tenantContext, dbContext);
            Assert.Null(tenantContext.TenantId);
        }
    }

    [Fact]
    public async Task InvokeAsync_ShouldNotResolveTenantId_WhenHostHeaderDoesNotMatchAnyTenant()
    {
        // Arrange
        var dbContext = CreateDbContext();
        var tenantContext = new FakeTenantContext();
        var middleware = new TenantMiddleware((innerContext) => Task.CompletedTask);

        var context = new DefaultHttpContext();
        context.Request.Host = new HostString("nonexistent.basewebapp.local");

        // Act
        await middleware.InvokeAsync(context, tenantContext, dbContext);

        // Assert
        Assert.Null(tenantContext.TenantId);
    }

    private BaseWebAppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<BaseWebAppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        
        var fakeTenantContext = new FakeTenantContext();
        return new BaseWebAppDbContext(options, fakeTenantContext);
    }

    private (BaseWebAppDbContext db, FakeTenantContext tenantContext) CreateDbContextWithTenantContext()
    {
        var options = new DbContextOptionsBuilder<BaseWebAppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var tenantContext = new FakeTenantContext();
        var db = new BaseWebAppDbContext(options, tenantContext);
        return (db, tenantContext);
    }

    private class FakeTenantContext : ITenantContext
    {
        public Guid? TenantId { get; set; }
        public void SetTenantId(Guid tenantId) => TenantId = tenantId;
    }

    [Fact]
    public async Task PublicLookup_ShouldReturnOk_WhenTenantExistsAndIsActive()
    {
        // Arrange
        var db = CreateDbContext();
        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Name = "Active Tenant",
            Identification = "active-tenant",
            Status = TenantStatus.Active
        };
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();

        var controller = new BaseWebApp.Api.Controllers.Global.TenantsController(db);

        // Act
        var result = await controller.PublicLookup("active-tenant");

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var type = okResult.Value!.GetType();
        var idProp = type.GetProperty("id")?.GetValue(okResult.Value);
        var nameProp = type.GetProperty("name")?.GetValue(okResult.Value);
        var identProp = type.GetProperty("identification")?.GetValue(okResult.Value);

        Assert.Equal(tenant.Id, idProp);
        Assert.Equal(tenant.Name, nameProp);
        Assert.Equal(tenant.Identification, identProp);
    }

    [Fact]
    public async Task PublicLookup_ShouldReturnNotFound_WhenTenantDoesNotExistOrIsInactive()
    {
        // Arrange
        var db = CreateDbContext();
        var inactiveTenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Name = "Inactive Tenant",
            Identification = "inactive-tenant",
            Status = TenantStatus.Suspended
        };
        db.Tenants.Add(inactiveTenant);
        await db.SaveChangesAsync();

        var controller = new BaseWebApp.Api.Controllers.Global.TenantsController(db);

        // Act & Assert (Not found)
        var result1 = await controller.PublicLookup("inactive-tenant");
        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result1);

        var result2 = await controller.PublicLookup("nonexistent-tenant");
        Assert.IsType<Microsoft.AspNetCore.Mvc.NotFoundObjectResult>(result2);
    }

    [Fact]
    public async Task Login_ShouldReturnOk_WhenCredentialsAreValidAndMembershipMatches()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Test Tenant",
            Identification = "test-tenant",
            Status = TenantStatus.Active
        };
        var person = new Person
        {
            Id = personId,
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@example.com"
        };
        var user = new UserAccount
        {
            Id = userId,
            PersonId = personId,
            Username = "jane",
            Email = "jane@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"),
            Status = UserAccountStatus.Active
        };
        var membership = new TenantMembership
        {
            Id = Guid.NewGuid(),
            PersonId = personId,
            TenantId = tenantId,
            Role = TenantMembershipRole.Member,
            Status = TenantMembershipStatus.Active
        };

        db.Tenants.Add(tenant);
        db.People.Add(person);
        db.UserAccounts.Add(user);
        db.TenantMemberships.Add(membership);
        await db.SaveChangesAsync();

        var jwtService = new JwtService();
        tenantContext.TenantId = tenantId;

        var controller = new BaseWebApp.Api.Controllers.Auth.AuthController(db, jwtService, tenantContext);
        var request = new BaseWebApp.Api.Controllers.Auth.LoginRequest("jane@example.com", "Password123");

        // Act
        var result = await controller.Login(request);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var type = okResult.Value!.GetType();
        var token = type.GetProperty("token")?.GetValue(okResult.Value) as string;
        var refreshToken = type.GetProperty("refreshToken")?.GetValue(okResult.Value) as string;
        var resolvedTenantId = type.GetProperty("tenantId")?.GetValue(okResult.Value);

        Assert.NotNull(token);
        Assert.NotNull(refreshToken);
        Assert.Equal(tenantId, resolvedTenantId);

        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var expectedHash = Convert.ToHexString(sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(refreshToken))).ToLowerInvariant();
        
        var updatedUser = await db.UserAccounts.IgnoreQueryFilters().FirstAsync(u => u.Id == userId);
        Assert.Equal(expectedHash, updatedUser.RefreshTokenHash);
    }

    [Fact]
    public async Task Login_ShouldReturnUnauthorized_WhenCredentialsAreInvalid()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var person = new Person
        {
            Id = personId,
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@example.com"
        };
        var user = new UserAccount
        {
            Id = userId,
            PersonId = personId,
            Username = "jane",
            Email = "jane@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"),
            Status = UserAccountStatus.Active
        };

        db.People.Add(person);
        db.UserAccounts.Add(user);
        await db.SaveChangesAsync();

        var jwtService = new JwtService();
        var controller = new BaseWebApp.Api.Controllers.Auth.AuthController(db, jwtService, tenantContext);

        // Act & Assert (Wrong password)
        var request1 = new BaseWebApp.Api.Controllers.Auth.LoginRequest("jane@example.com", "WrongPassword");
        var result1 = await controller.Login(request1);
        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedObjectResult>(result1);

        // Act & Assert (Wrong email)
        var request2 = new BaseWebApp.Api.Controllers.Auth.LoginRequest("wrong@example.com", "Password123");
        var result2 = await controller.Login(request2);
        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedObjectResult>(result2);
    }

    [Fact]
    public async Task Login_ShouldEnforceTenantBoundaries()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var person = new Person
        {
            Id = personId,
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@example.com"
        };
        var user = new UserAccount
        {
            Id = userId,
            PersonId = personId,
            Username = "jane",
            Email = "jane@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"),
            Status = UserAccountStatus.Active
        };
        var membershipA = new TenantMembership
        {
            Id = Guid.NewGuid(),
            PersonId = personId,
            TenantId = tenantA,
            Role = TenantMembershipRole.Member,
            Status = TenantMembershipStatus.Active
        };

        db.People.Add(person);
        db.UserAccounts.Add(user);
        db.TenantMemberships.Add(membershipA);
        await db.SaveChangesAsync();

        var jwtService = new JwtService();

        // Case 1: _tenantContext.TenantId is tenantB (mismatched) -> Should return 403 Forbidden
        tenantContext.TenantId = tenantB;
        var controller = new BaseWebApp.Api.Controllers.Auth.AuthController(db, jwtService, tenantContext);
        var request = new BaseWebApp.Api.Controllers.Auth.LoginRequest("jane@example.com", "Password123");
        var result1 = await controller.Login(request);
        var objectResult = Assert.IsType<Microsoft.AspNetCore.Mvc.ObjectResult>(result1);
        Assert.Equal(403, objectResult.StatusCode);

        // Case 2: _tenantContext.TenantId is null (localhost) -> Should fall back to tenantA and succeed (200 OK)
        tenantContext.TenantId = null;
        var result2 = await controller.Login(request);
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result2);
        var type = okResult.Value!.GetType();
        var resolvedTenantId = type.GetProperty("tenantId")?.GetValue(okResult.Value);
        Assert.Equal(tenantA, resolvedTenantId);
    }

    [Fact]
    public async Task Refresh_ShouldReturnNewTokens_WhenRefreshTokenIsValid()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var person = new Person
        {
            Id = personId,
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@example.com"
        };

        var rawRefreshToken = "old-raw-refresh-token-value";
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hashedRefreshToken = Convert.ToHexString(sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawRefreshToken))).ToLowerInvariant();

        var user = new UserAccount
        {
            Id = userId,
            PersonId = personId,
            Username = "jane",
            Email = "jane@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"),
            Status = UserAccountStatus.Active,
            RefreshTokenHash = hashedRefreshToken,
            RefreshTokenExpiresAt = DateTime.UtcNow.AddHours(2)
        };
        var membership = new TenantMembership
        {
            Id = Guid.NewGuid(),
            PersonId = personId,
            TenantId = tenantId,
            Role = TenantMembershipRole.Member,
            Status = TenantMembershipStatus.Active
        };

        db.People.Add(person);
        db.UserAccounts.Add(user);
        db.TenantMemberships.Add(membership);
        await db.SaveChangesAsync();

        var jwtService = new JwtService();
        tenantContext.TenantId = tenantId;

        var controller = new BaseWebApp.Api.Controllers.Auth.AuthController(db, jwtService, tenantContext);
        var request = new BaseWebApp.Api.Controllers.Auth.RefreshRequest(rawRefreshToken);

        // Act
        var result = await controller.Refresh(request);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var type = okResult.Value!.GetType();
        var newToken = type.GetProperty("token")?.GetValue(okResult.Value) as string;
        var newRefreshToken = type.GetProperty("refreshToken")?.GetValue(okResult.Value) as string;
        var resolvedTenantId = type.GetProperty("tenantId")?.GetValue(okResult.Value);

        Assert.NotNull(newToken);
        Assert.NotNull(newRefreshToken);
        Assert.NotEqual(rawRefreshToken, newRefreshToken);
        Assert.Equal(tenantId, resolvedTenantId);

        var newHashedToken = Convert.ToHexString(sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(newRefreshToken))).ToLowerInvariant();
        var updatedUser = await db.UserAccounts.IgnoreQueryFilters().FirstAsync(u => u.Id == userId);
        Assert.Equal(newHashedToken, updatedUser.RefreshTokenHash);
    }

    [Fact]
    public async Task Refresh_ShouldReturnUnauthorized_WhenTokenIsExpiredOrInvalid()
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var person = new Person
        {
            Id = personId,
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@example.com"
        };

        var rawRefreshToken = "old-raw-refresh-token-value";
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hashedRefreshToken = Convert.ToHexString(sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawRefreshToken))).ToLowerInvariant();

        var user = new UserAccount
        {
            Id = userId,
            PersonId = personId,
            Username = "jane",
            Email = "jane@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"),
            Status = UserAccountStatus.Active,
            RefreshTokenHash = hashedRefreshToken,
            RefreshTokenExpiresAt = DateTime.UtcNow.AddHours(-1) // Expired!
        };

        db.People.Add(person);
        db.UserAccounts.Add(user);
        await db.SaveChangesAsync();

        var jwtService = new JwtService();
        var controller = new BaseWebApp.Api.Controllers.Auth.AuthController(db, jwtService, tenantContext);

        // Case 1: Call with expired token -> Should return Unauthorized
        var requestExpired = new BaseWebApp.Api.Controllers.Auth.RefreshRequest(rawRefreshToken);
        var result1 = await controller.Refresh(requestExpired);
        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedObjectResult>(result1);

        // Case 2: Call with non-existent/invalid token -> Should return Unauthorized
        var requestInvalid = new BaseWebApp.Api.Controllers.Auth.RefreshRequest("some-random-unknown-token");
        var result2 = await controller.Refresh(requestInvalid);
        Assert.IsType<Microsoft.AspNetCore.Mvc.UnauthorizedObjectResult>(result2);
    }

    [Theory]
    [InlineData(true, PlatformAdminStatus.Active)]
    [InlineData(false, PlatformAdminStatus.Revoked)]
    [InlineData(false, null)]
    public async Task Login_ShouldSetPlatformAdminClaimCorrectly(bool expectedClaimValue, PlatformAdminStatus? status)
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Test Tenant",
            Identification = "test-tenant",
            Status = TenantStatus.Active
        };
        var person = new Person
        {
            Id = personId,
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@example.com"
        };
        var user = new UserAccount
        {
            Id = userId,
            PersonId = personId,
            Username = "jane",
            Email = "jane@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"),
            Status = UserAccountStatus.Active
        };
        var membership = new TenantMembership
        {
            Id = Guid.NewGuid(),
            PersonId = personId,
            TenantId = tenantId,
            Role = TenantMembershipRole.Member,
            Status = TenantMembershipStatus.Active
        };

        db.Tenants.Add(tenant);
        db.People.Add(person);
        db.UserAccounts.Add(user);
        db.TenantMemberships.Add(membership);

        if (status.HasValue)
        {
            var platformAdmin = new PlatformAdmin
            {
                Id = Guid.NewGuid(),
                PersonId = personId,
                Status = status.Value,
                CreatedBy = "test"
            };
            db.PlatformAdmins.Add(platformAdmin);
        }

        await db.SaveChangesAsync();

        var jwtService = new JwtService();
        tenantContext.TenantId = tenantId;

        var controller = new BaseWebApp.Api.Controllers.Auth.AuthController(db, jwtService, tenantContext);
        var request = new BaseWebApp.Api.Controllers.Auth.LoginRequest("jane@example.com", "Password123");

        // Act
        var result = await controller.Login(request);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var type = okResult.Value!.GetType();
        var token = type.GetProperty("token")?.GetValue(okResult.Value) as string;
        Assert.NotNull(token);

        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(token);
        var isPlatformAdminClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "isPlatformAdmin")?.Value;

        Assert.Equal(expectedClaimValue.ToString().ToLower(), isPlatformAdminClaim);
    }

    [Theory]
    [InlineData(true, PlatformAdminStatus.Active)]
    [InlineData(false, PlatformAdminStatus.Revoked)]
    [InlineData(false, null)]
    public async Task Refresh_ShouldSetPlatformAdminClaimCorrectly(bool expectedClaimValue, PlatformAdminStatus? status)
    {
        // Arrange
        var (db, tenantContext) = CreateDbContextWithTenantContext();
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var person = new Person
        {
            Id = personId,
            FirstName = "Jane",
            LastName = "Doe",
            Email = "jane@example.com"
        };

        var rawRefreshToken = "old-raw-refresh-token-value";
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var hashedRefreshToken = Convert.ToHexString(sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawRefreshToken))).ToLowerInvariant();

        var user = new UserAccount
        {
            Id = userId,
            PersonId = personId,
            Username = "jane",
            Email = "jane@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"),
            Status = UserAccountStatus.Active,
            RefreshTokenHash = hashedRefreshToken,
            RefreshTokenExpiresAt = DateTime.UtcNow.AddHours(2)
        };
        var membership = new TenantMembership
        {
            Id = Guid.NewGuid(),
            PersonId = personId,
            TenantId = tenantId,
            Role = TenantMembershipRole.Member,
            Status = TenantMembershipStatus.Active
        };

        db.People.Add(person);
        db.UserAccounts.Add(user);
        db.TenantMemberships.Add(membership);

        if (status.HasValue)
        {
            var platformAdmin = new PlatformAdmin
            {
                Id = Guid.NewGuid(),
                PersonId = personId,
                Status = status.Value,
                CreatedBy = "test"
            };
            db.PlatformAdmins.Add(platformAdmin);
        }

        await db.SaveChangesAsync();

        var jwtService = new JwtService();
        tenantContext.TenantId = tenantId;

        var controller = new BaseWebApp.Api.Controllers.Auth.AuthController(db, jwtService, tenantContext);
        var request = new BaseWebApp.Api.Controllers.Auth.RefreshRequest(rawRefreshToken);

        // Act
        var result = await controller.Refresh(request);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result);
        var type = okResult.Value!.GetType();
        var token = type.GetProperty("token")?.GetValue(okResult.Value) as string;
        Assert.NotNull(token);

        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(token);
        var isPlatformAdminClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "isPlatformAdmin")?.Value;

        Assert.Equal(expectedClaimValue.ToString().ToLower(), isPlatformAdminClaim);
    }
}