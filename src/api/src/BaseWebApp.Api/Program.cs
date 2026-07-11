using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using System.Text;
using BaseWebApp.Domain.Interfaces;
using BaseWebApp.Infrastructure.Context;
using BaseWebApp.Infrastructure.Data;
using BaseWebApp.Application.Interfaces;
using BaseWebApp.Infrastructure.Services;
using BaseWebApp.Api.Middleware;
using BaseWebApp.Domain.Entities;
using BaseWebApp.Domain.Enums;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Register DB and Context
var connectionString = "Server=127.0.0.1;Port=3306;Database=basewebapp_db;User=root;Password=rootpassword;";
builder.Services.AddDbContext<BaseWebAppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<IJwtService, JwtService>();

// Register JWT Auth
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "basewebapp",
            ValidAudience = "basewebapp",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("SuperSecretKeyMustBe32BytesLong!!!"))
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("TenantMember", policy => policy.RequireClaim("role", "admin", "member"));
    options.AddPolicy("TenantAdmin", policy => policy.RequireClaim("role", "admin"));
    options.AddPolicy("PlatformAdmin", policy => policy.RequireClaim("isPlatformAdmin", "true"));
});

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.SetIsOriginAllowed(origin =>
        {
            var host = new Uri(origin).Host;
            return host == "localhost" || host.EndsWith(".basewebapp.local");
        })
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

var app = builder.Build();

app.UseRouting();

// CORS must be before Authentication
app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseMiddleware<TenantMiddleware>();
app.UseAuthorization();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BaseWebAppDbContext>();
    db.Database.Migrate();
    if (!db.Tenants.Any())
    {
        var tenantId = Guid.NewGuid();
        var personId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        
        var tenant = new Tenant
        {
            Id = tenantId,
            Name = "Demo Company",
            Identification = "demo.basewebapp.local",
            Status = TenantStatus.Active,
            Plan = TenantPlan.Starter,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        
        var person = new Person
        {
            Id = personId,
            FirstName = "John",
            LastName = "Doe",
            Email = "demo@basewebapp.com",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        
        var user = new UserAccount
        {
            Id = userId,
            PersonId = personId,
            Username = "demouser",
            Email = "demo@basewebapp.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("DemoPassword123"),
            Status = UserAccountStatus.Active,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        
        var membership = new TenantMembership
        {
            Id = Guid.NewGuid(),
            PersonId = personId,
            TenantId = tenantId,
            Role = TenantMembershipRole.Admin,
            Status = TenantMembershipStatus.Active,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        
        db.Tenants.Add(tenant);
        db.People.Add(person);
        db.UserAccounts.Add(user);
        db.TenantMemberships.Add(membership);

        var adminPersonId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        var adminPerson = new Person
        {
            Id = adminPersonId,
            FirstName = "Platform",
            LastName = "Administrator",
            Email = "admin@basewebapp.com",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var adminUser = new UserAccount
        {
            Id = adminUserId,
            PersonId = adminPersonId,
            Username = "adminuser",
            Email = "admin@basewebapp.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("AdminPassword123"),
            Status = UserAccountStatus.Active,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var platformAdmin = new PlatformAdmin
        {
            Id = Guid.NewGuid(),
            PersonId = adminPersonId,
            Status = PlatformAdminStatus.Active,
            CreatedBy = "System",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var adminMembership = new TenantMembership
        {
            Id = Guid.NewGuid(),
            PersonId = adminPersonId,
            TenantId = tenantId,
            Role = TenantMembershipRole.Admin,
            Status = TenantMembershipStatus.Active,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.People.Add(adminPerson);
        db.UserAccounts.Add(adminUser);
        db.PlatformAdmins.Add(platformAdmin);
        db.TenantMemberships.Add(adminMembership);

        db.SaveChanges();
    }

    // Ensure the platform admin has at least one tenant membership so they can log in
    var existingAdminPerson = db.People.IgnoreQueryFilters().Include(p => p.Memberships).FirstOrDefault(p => p.Email == "admin@basewebapp.com");
    if (existingAdminPerson != null && !existingAdminPerson.Memberships.Any())
    {
        var firstTenant = db.Tenants.IgnoreQueryFilters().FirstOrDefault();
        if (firstTenant != null)
        {
            var adminMembership = new TenantMembership
            {
                Id = Guid.NewGuid(),
                PersonId = existingAdminPerson.Id,
                TenantId = firstTenant.Id,
                Role = TenantMembershipRole.Admin,
                Status = TenantMembershipStatus.Active,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            db.TenantMemberships.Add(adminMembership);
            db.SaveChanges();
        }
    }
}

app.Run();
