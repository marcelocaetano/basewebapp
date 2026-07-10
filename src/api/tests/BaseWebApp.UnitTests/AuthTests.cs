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

    private class FakeTenantContext : ITenantContext
    {
        public Guid? TenantId { get; private set; }
        public void SetTenantId(Guid tenantId) => TenantId = tenantId;
    }
}