# SaaS Base Web Application Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Create a multi-tenant SaaS foundation app with Next.js 16 / React 19 frontend (in `src/web`), ASP.NET Core 10 Clean Architecture backend, MySQL database (Docker), automatic tenant query filtering, JWT Auth, and a simplified Projects CRUD module.

**Architecture:** Client requests resolve the tenant based on hostname/subdomain. The backend extracts `tenantId` from JWT claims (or custom impersonation headers) via middleware, registering it to an request-scoped `ITenantContext` which is utilized by EF Core global query filters to isolate data.

**Tech Stack:**
- Frontend: Next.js 16, React 19, Tailwind CSS 4, Zustand, React Hook Form, Zod.
- Backend: ASP.NET Core 10 Web API, EF Core, Pomelo.EntityFrameworkCore.MySql, BCrypt.Net-Next, FluentValidation, Serilog.
- Database: MySQL 8.0 (Docker).

## Global Constraints
- Target frontend directory: `src/web/`
- Target backend directory: `src/api/`
- Database: MySQL 8.0
- Tenant resolution: Hostname-based (e.g. `company.basewebapp.local`)
- Keep `UserAccount` and `Person` decoupled (identical to reference design)

---

### Task 1: Scaffolding, Docker, and Solution Setup

**Files:**
- Create: `docker-compose.yml`
- Create: `src/api/BaseWebApp.sln`
- Create: `src/api/src/BaseWebApp.Domain/BaseWebApp.Domain.csproj`
- Create: `src/api/src/BaseWebApp.Application/BaseWebApp.Application.csproj`
- Create: `src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj`
- Create: `src/api/src/BaseWebApp.Api/BaseWebApp.Api.csproj`
- Create: `src/api/tests/BaseWebApp.UnitTests/BaseWebApp.UnitTests.csproj`

**Interfaces:**
- Consumes: None
- Produces: Initial C# solution structure and running MySQL Docker service.

- [ ] **Step 1: Create the root `docker-compose.yml`**
  Write the docker-compose file to launch MySQL 8.0:
  ```yaml
  services:
    mysql:
      image: mysql:8.0
      container_name: basewebapp-mysql
      restart: unless-stopped
      environment:
        MYSQL_ROOT_PASSWORD: rootpassword
        MYSQL_DATABASE: basewebapp_db
        MYSQL_USER: dbuser
        MYSQL_PASSWORD: dbpassword
      ports:
        - "127.0.0.1:3306:3306"
      volumes:
        - mysql_data:/var/lib/mysql
  volumes:
    mysql_data:
  ```

- [ ] **Step 2: Create C# Projects and Solution**
  Run commands to create the Clean Architecture class libraries, Web API, and tests:
  ```bash
  mkdir -p src/api/src src/api/tests
  dotnet new sln -n BaseWebApp -o src/api
  
  dotnet new classlib -n BaseWebApp.Domain -o src/api/src/BaseWebApp.Domain
  dotnet new classlib -n BaseWebApp.Application -o src/api/src/BaseWebApp.Application
  dotnet new classlib -n BaseWebApp.Infrastructure -o src/api/src/BaseWebApp.Infrastructure
  dotnet new webapi -n BaseWebApp.Api -o src/api/src/BaseWebApp.Api --no-openapi
  dotnet new xunit -n BaseWebApp.UnitTests -o src/api/tests/BaseWebApp.UnitTests
  ```

- [ ] **Step 3: Setup Project References**
  Add dependencies and references:
  ```bash
  dotnet sln src/api/BaseWebApp.sln add src/api/src/BaseWebApp.Domain/BaseWebApp.Domain.csproj
  dotnet sln src/api/BaseWebApp.sln add src/api/src/BaseWebApp.Application/BaseWebApp.Application.csproj
  dotnet sln src/api/BaseWebApp.sln add src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj
  dotnet sln src/api/BaseWebApp.sln add src/api/src/BaseWebApp.Api/BaseWebApp.Api.csproj
  dotnet sln src/api/BaseWebApp.sln add src/api/tests/BaseWebApp.UnitTests/BaseWebApp.UnitTests.csproj
  
  dotnet add src/api/src/BaseWebApp.Application/BaseWebApp.Application.csproj reference src/api/src/BaseWebApp.Domain/BaseWebApp.Domain.csproj
  dotnet add src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj reference src/api/src/BaseWebApp.Application/BaseWebApp.Application.csproj
  dotnet add src/api/src/BaseWebApp.Api/BaseWebApp.Api.csproj reference src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj
  dotnet add src/api/tests/BaseWebApp.UnitTests/BaseWebApp.UnitTests.csproj reference src/api/src/BaseWebApp.Application/BaseWebApp.Application.csproj
  ```

- [ ] **Step 4: Spin up Docker and run build**
  Run command: `docker-compose up -d`
  Verify docker containers are running. Build the solution:
  Run command: `dotnet build src/api/BaseWebApp.sln`
  Expected: Build succeeds with 0 errors.

- [ ] **Step 5: Commit**
  ```bash
  git add docker-compose.yml src/api/
  git commit -m "chore: initial Clean Architecture scaffolding and docker configuration"
  ```

---

### Task 2: Domain Layer Entities & Tenant Interfaces

**Files:**
- Create: `src/api/src/BaseWebApp.Domain/Interfaces/ITenantEntity.cs`
- Create: `src/api/src/BaseWebApp.Domain/Interfaces/ITenantContext.cs`
- Create: `src/api/src/BaseWebApp.Domain/Interfaces/IAuditableEntity.cs`
- Create: `src/api/src/BaseWebApp.Domain/Enums/TenantStatus.cs`
- Create: `src/api/src/BaseWebApp.Domain/Entities/Tenant.cs`
- Create: `src/api/src/BaseWebApp.Domain/Entities/Person.cs`
- Create: `src/api/src/BaseWebApp.Domain/Entities/UserAccount.cs`
- Create: `src/api/src/BaseWebApp.Domain/Entities/TenantMembership.cs`
- Create: `src/api/src/BaseWebApp.Domain/Entities/TenantSettings.cs`
- Create: `src/api/src/BaseWebApp.Domain/Entities/Project.cs`

**Interfaces:**
- Consumes: Solution layout from Task 1.
- Produces: C# Domain Entity classes and Enums.

- [ ] **Step 1: Write Domain Interfaces**
  Create `src/api/src/BaseWebApp.Domain/Interfaces/ITenantEntity.cs`:
  ```csharp
  namespace BaseWebApp.Domain.Interfaces;
  public interface ITenantEntity { Guid TenantId { get; set; } }
  ```
  Create `src/api/src/BaseWebApp.Domain/Interfaces/ITenantContext.cs`:
  ```csharp
  namespace BaseWebApp.Domain.Interfaces;
  public interface ITenantContext 
  { 
      Guid? TenantId { get; }
      void SetTenantId(Guid tenantId);
  }
  ```
  Create `src/api/src/BaseWebApp.Domain/Interfaces/IAuditableEntity.cs`:
  ```csharp
  namespace BaseWebApp.Domain.Interfaces;
  public interface IAuditableEntity
  {
      DateTime CreatedAt { get; set; }
      DateTime UpdatedAt { get; set; }
  }
  ```

- [ ] **Step 2: Write Enums and Entities**
  Create `src/api/src/BaseWebApp.Domain/Enums/TenantStatus.cs`:
  ```csharp
  namespace BaseWebApp.Domain.Enums;
  public enum TenantStatus { Pending = 0, Active = 1, Suspended = 2, Deactivated = 3 }
  public enum TenantPlan { Starter = 0, Professional = 1, Enterprise = 2 }
  public enum UserAccountStatus { Active = 0, Locked = 1, Suspended = 2 }
  public enum TenantMembershipRole { Admin = 0, Member = 1, External = 2 }
  public enum TenantMembershipStatus { Active = 0, Suspended = 1, Inactive = 2 }
  public enum ProjectStatus { Active = 0, Completed = 1, Archived = 2 }
  ```
  Create `src/api/src/BaseWebApp.Domain/Entities/Tenant.cs`:
  ```csharp
  using BaseWebApp.Domain.Enums;
  using BaseWebApp.Domain.Interfaces;
  namespace BaseWebApp.Domain.Entities;
  public class Tenant : IAuditableEntity
  {
      public Guid Id { get; set; }
      public string Name { get; set; } = string.Empty;
      public string Identification { get; set; } = string.Empty;
      public TenantStatus Status { get; set; } = TenantStatus.Pending;
      public TenantPlan Plan { get; set; } = TenantPlan.Starter;
      public string? LimitsJson { get; set; }
      public string? UsageJson { get; set; }
      public string? CompanyJson { get; set; }
      public DateTime CreatedAt { get; set; }
      public DateTime UpdatedAt { get; set; }
      public DateTime? ActivatedAt { get; set; }
      public DateTime? SuspendedAt { get; set; }
      public DateTime? DeactivatedAt { get; set; }
  }
  ```
  Create `src/api/src/BaseWebApp.Domain/Entities/Person.cs`:
  ```csharp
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
      public ICollection<TenantMembership> Memberships { get; set; } = new List<TenantMembership>();
  }
  ```
  Create `src/api/src/BaseWebApp.Domain/Entities/UserAccount.cs`:
  ```csharp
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
  ```
  Create `src/api/src/BaseWebApp.Domain/Entities/TenantMembership.cs`:
  ```csharp
  using BaseWebApp.Domain.Enums;
  using BaseWebApp.Domain.Interfaces;
  namespace BaseWebApp.Domain.Entities;
  public class TenantMembership : ITenantEntity, IAuditableEntity
  {
      public Guid Id { get; set; }
      public Guid PersonId { get; set; }
      public Guid TenantId { get; set; }
      public TenantMembershipRole Role { get; set; } = TenantMembershipRole.Member;
      public TenantMembershipStatus Status { get; set; } = TenantMembershipStatus.Active;
      public string? Department { get; set; }
      public string? JobTitle { get; set; }
      public DateTime? JoinedAt { get; set; }
      public DateTime CreatedAt { get; set; }
      public DateTime UpdatedAt { get; set; }
      
      public Person Person { get; set; } = null!;
      public Tenant Tenant { get; set; } = null!;
  }
  ```
  Create `src/api/src/BaseWebApp.Domain/Entities/TenantSettings.cs`:
  ```csharp
  using BaseWebApp.Domain.Interfaces;
  namespace BaseWebApp.Domain.Entities;
  public class TenantSettings : ITenantEntity, IAuditableEntity
  {
      public Guid Id { get; set; }
      public Guid TenantId { get; set; }
      public string Category { get; set; } = string.Empty;
      public string SettingsJson { get; set; } = "{}";
      public DateTime CreatedAt { get; set; }
      public DateTime UpdatedAt { get; set; }
      
      public Tenant Tenant { get; set; } = null!;
  }
  ```
  Create `src/api/src/BaseWebApp.Domain/Entities/Project.cs`:
  ```csharp
  using BaseWebApp.Domain.Enums;
  using BaseWebApp.Domain.Interfaces;
  namespace BaseWebApp.Domain.Entities;
  public class Project : ITenantEntity, IAuditableEntity
  {
      public Guid Id { get; set; }
      public Guid TenantId { get; set; }
      public string Name { get; set; } = string.Empty;
      public string? Description { get; set; }
      public ProjectStatus Status { get; set; } = ProjectStatus.Active;
      public DateTime CreatedAt { get; set; }
      public DateTime UpdatedAt { get; set; }
      
      public Tenant Tenant { get; set; } = null!;
  }
  ```

- [ ] **Step 3: Run C# build**
  Run: `dotnet build src/api/BaseWebApp.sln`
  Expected: SUCCESS

- [ ] **Step 4: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Domain/
  git commit -m "feat: add core domain interfaces, enums, and entities"
  ```

---

### Task 3: Infrastructure Database Context & MySQL Setup

**Files:**
- Create: `src/api/src/BaseWebApp.Infrastructure/Context/TenantContext.cs`
- Create: `src/api/src/BaseWebApp.Infrastructure/Data/BaseWebAppDbContext.cs`
- Create: `src/api/src/BaseWebApp.Infrastructure/Data/BaseWebAppDbContextFactory.cs`
- Modify: `src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj`

**Interfaces:**
- Consumes: Domain entities and interfaces from Task 2.
- Produces: EF Core MySQL mapping, DbContext, and command execution for migrations.

- [ ] **Step 1: Add Pomelo and EF Core packages to Infrastructure**
  Run commands:
  ```bash
  dotnet add src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj package Pomelo.EntityFrameworkCore.MySql
  dotnet add src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj package Microsoft.EntityFrameworkCore.Design
  dotnet add src/api/src/BaseWebApp.Api/BaseWebApp.Api.csproj package Microsoft.EntityFrameworkCore.Design
  ```

- [ ] **Step 2: Implement TenantContext and DbContext**
  Create `src/api/src/BaseWebApp.Infrastructure/Context/TenantContext.cs`:
  ```csharp
  using BaseWebApp.Domain.Interfaces;
  namespace BaseWebApp.Infrastructure.Context;
  public class TenantContext : ITenantContext
  {
      public Guid? TenantId { get; private set; }
      public void SetTenantId(Guid tenantId) => TenantId = tenantId;
  }
  ```
  Create `src/api/src/BaseWebApp.Infrastructure/Data/BaseWebAppDbContext.cs`:
  ```csharp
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
      
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
          base.OnModelCreating(modelBuilder);
          
          // Configure relationships
          modelBuilder.Entity<UserAccount>()
              .HasOne(u => u.Person)
              .WithOne(p => p.UserAccount)
              .HasForeignKey<UserAccount>(u => u.PersonId);
              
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
      
      public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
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
          
          return base.SaveChangesAsync(cancellationToken);
      }
  }
  ```

- [ ] **Step 3: Create DbContext Design-time Factory**
  Create `src/api/src/BaseWebApp.Infrastructure/Data/BaseWebAppDbContextFactory.cs` (to allow running EF Core CLI migrations):
  ```csharp
  using Microsoft.EntityFrameworkCore;
  using Microsoft.EntityFrameworkCore.Design;
  using BaseWebApp.Domain.Interfaces;
  namespace BaseWebApp.Infrastructure.Data;
  public class BaseWebAppDbContextFactory : IDesignTimeDbContextFactory<BaseWebAppWebAppDbContext>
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
  ```

- [ ] **Step 4: Create EF Core Migrations and Seed Db**
  Verify MySQL Docker is running. Run commands:
  ```bash
  dotnet tool install --global dotnet-ef || true
  dotnet ef migrations add InitialCreate \
    --project src/api/src/BaseWebApp.Infrastructure/ \
    --startup-project src/api/src/BaseWebApp.Api/
  dotnet ef database update \
    --project src/api/src/BaseWebApp.Infrastructure/ \
    --startup-project src/api/src/BaseWebApp.Api/
  ```
  Expected: Database updates successfully.

- [ ] **Step 5: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Infrastructure/
  git commit -m "feat: configure Pomelo MySQL db context, design-time factory, and initial migration"
  ```

---

### Task 4: JWT Auth Service and Tenant Middleware

**Files:**
- Create: `src/api/src/BaseWebApp.Application/Interfaces/IJwtService.cs`
- Create: `src/api/src/BaseWebApp.Infrastructure/Services/JwtService.cs`
- Create: `src/api/src/BaseWebApp.Api/Middleware/TenantMiddleware.cs`
- Modify: `src/api/src/BaseWebApp.Api/Program.cs`
- Modify: `src/api/src/BaseWebApp.Api/appsettings.json`

**Interfaces:**
- Consumes: `ITenantContext` and `BaseWebAppDbContext` from previous tasks.
- Produces: JWT validation, authentication policies, and Tenant ID binding to requests.

- [ ] **Step 1: Install packages for JWT Bearer Authentication**
  Run commands:
  ```bash
  dotnet add src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj package Microsoft.AspNetCore.Authentication.JwtBearer
  dotnet add src/api/src/BaseWebApp.Api/BaseWebApp.Api.csproj package Microsoft.AspNetCore.Authentication.JwtBearer
  dotnet add src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj package System.IdentityModel.Tokens.Jwt
  dotnet add src/api/src/BaseWebApp.Infrastructure/BaseWebApp.Infrastructure.csproj package BCrypt.Net-Next
  ```

- [ ] **Step 2: Add JWT Interface and Service**
  Create `src/api/src/BaseWebApp.Application/Interfaces/IJwtService.cs`:
  ```csharp
  namespace BaseWebApp.Application.Interfaces;
  public interface IJwtService
  {
      string GenerateAccessToken(Guid userId, string email, Guid tenantId, string role, bool isPlatformAdmin);
      string GenerateRefreshToken();
  }
  ```
  Create `src/api/src/BaseWebApp.Infrastructure/Services/JwtService.cs`:
  ```csharp
  using System.Security.Claims;
  using System.Security.Cryptography;
  using System.Text;
  using Microsoft.IdentityModel.Tokens;
  using System.IdentityModel.Tokens.Jwt;
  using BaseWebApp.Application.Interfaces;
  namespace BaseWebApp.Infrastructure.Services;
  public class JwtService : IJwtService
  {
      private readonly string _secret = "SuperSecretKeyMustBe32BytesLong!!!"; // For local testing, configure properly in Program.cs
      public string GenerateAccessToken(Guid userId, string email, Guid tenantId, string role, bool isPlatformAdmin)
      {
          var claims = new[]
          {
              new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
              new Claim(JwtRegisteredClaimNames.Email, email),
              new Claim("tenantId", tenantId.ToString()),
              new Claim("role", role),
              new Claim("isPlatformAdmin", isPlatformAdmin.ToString().ToLower())
          };
          var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
          var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
          var token = new JwtSecurityToken(
              issuer: "basewebapp",
              audience: "basewebapp",
              claims: claims,
              expires: DateTime.UtcNow.AddMinutes(60),
              signingCredentials: creds
          );
          return new JwtSecurityTokenHandler().WriteToken(token);
      }
      public string GenerateRefreshToken()
      {
          var randomNumber = new byte[32];
          using var rng = RandomNumberGenerator.Create();
          rng.GetBytes(randomNumber);
          return Convert.ToBase64String(randomNumber);
      }
  }
  ```

- [ ] **Step 3: Create TenantMiddleware**
  Create `src/api/src/BaseWebApp.Api/Middleware/TenantMiddleware.cs`:
  ```csharp
  using BaseWebApp.Domain.Interfaces;
  namespace BaseWebApp.Api.Middleware;
  public class TenantMiddleware
  {
      private readonly RequestDelegate _next;
      public TenantMiddleware(RequestDelegate next) => _next = next;
      
      public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
      {
          var tenantIdClaim = context.User.FindFirst("tenantId")?.Value;
          var headerTenantId = context.Request.Headers["X-Tenant-Id"].FirstOrDefault();
          var isPlatformAdmin = context.User.FindFirst("isPlatformAdmin")?.Value == "true";
          
          string? resolvedTenantId = isPlatformAdmin && !string.IsNullOrEmpty(headerTenantId)
              ? headerTenantId
              : tenantIdClaim;
              
          if (!string.IsNullOrEmpty(resolvedTenantId) && Guid.TryParse(resolvedTenantId, out var tenantGuid))
          {
              tenantContext.SetTenantId(tenantGuid);
          }
          await _next(context);
      }
  }
  ```

- [ ] **Step 4: Update Program.cs and Appsettings**
  Modify `src/api/src/BaseWebApp.Api/Program.cs` to add Auth configuration and DbContext registration:
  ```csharp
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
  
  var app = builder.Build();
  
  app.UseRouting();
  app.UseAuthentication();
  app.UseAuthorization();
  app.UseMiddleware<TenantMiddleware>();
  
  app.MapControllers();
  app.Run();
  ```

- [ ] **Step 5: Run C# build**
  Run: `dotnet build src/api/BaseWebApp.sln`
  Expected: SUCCESS

- [ ] **Step 6: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Application/ src/api/src/BaseWebApp.Infrastructure/Services/ src/api/src/BaseWebApp.Api/Middleware/ src/api/src/BaseWebApp.Api/Program.cs
  git commit -m "feat: add JWT service, registration, and TenantMiddleware"
  ```

---

### Task 5: Authentication Controllers & Public Tenant Lookup Controllers

**Files:**
- Create: `src/api/src/BaseWebApp.Api/Controllers/Global/TenantsController.cs`
- Create: `src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs`

**Interfaces:**
- Consumes: JwtService, BaseWebAppDbContext, and ITenantContext.
- Produces: Authentication routes (`/api/v1/auth/login`, `/api/v1/auth/refresh`) and Tenant public lookup (`/api/v1/tenants/lookup`).

- [ ] **Step 1: Create Public/Global TenantsController**
  Create `src/api/src/BaseWebApp.Api/Controllers/Global/TenantsController.cs`:
  ```csharp
  using Microsoft.AspNetCore.Mvc;
  using Microsoft.AspNetCore.Authorization;
  using Microsoft.EntityFrameworkCore;
  using BaseWebApp.Infrastructure.Data;
  using BaseWebApp.Domain.Entities;
  using BaseWebApp.Domain.Enums;
  
  namespace BaseWebApp.Api.Controllers.Global;
  
  [ApiController]
  [Route("api/v1/tenants")]
  public class TenantsController : ControllerBase
  {
      private readonly BaseWebAppDbContext _db;
      public TenantsController(BaseWebAppDbContext db) => _db = db;
      
      [HttpGet("lookup")]
      [AllowAnonymous]
      public async Task<IActionResult> PublicLookup([FromQuery] string identification)
      {
          if (string.IsNullOrWhiteSpace(identification))
              return BadRequest(new { message = "Identification is required" });
              
          var tenant = await _db.Tenants.AsNoTracking()
              .FirstOrDefaultAsync(t => t.Identification == identification.Trim().ToLower()
                  && t.Status == TenantStatus.Active);
                  
          if (tenant is null)
              return NotFound(new { message = $"Tenant '{identification}' not found" });
              
          return Ok(new { id = tenant.Id, name = tenant.Name, identification = tenant.Identification });
      }
  }
  ```

- [ ] **Step 2: Create AuthController**
  Create `src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs`:
  ```csharp
  using Microsoft.AspNetCore.Mvc;
  using Microsoft.AspNetCore.Authorization;
  using Microsoft.EntityFrameworkCore;
  using BaseWebApp.Infrastructure.Data;
  using BaseWebApp.Application.Interfaces;
  using BaseWebApp.Domain.Entities;
  using BaseWebApp.Domain.Enums;
  
  namespace BaseWebApp.Api.Controllers.Auth;
  
  public record LoginRequest(string Email, string Password);
  
  [ApiController]
  [Route("api/v1/auth")]
  public class AuthController : ControllerBase
  {
      private readonly BaseWebAppDbContext _db;
      private readonly IJwtService _jwtService;
      public AuthController(BaseWebAppDbContext db, IJwtService jwtService)
      {
          _db = db;
          _jwtService = jwtService;
      }
      
      [HttpPost("login")]
      [AllowAnonymous]
      public async Task<IActionResult> Login([FromBody] LoginRequest request)
      {
          var user = await _db.UserAccounts
              .Include(u => u.Person)
              .ThenInclude(p => p.Memberships)
              .FirstOrDefaultAsync(u => u.Email == request.Email);
              
          if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
              return Unauthorized(new { message = "Invalid email or password" });
              
          var membership = user.Person.Memberships.FirstOrDefault(m => m.Status == TenantMembershipStatus.Active);
          if (membership is null)
              return Forbid(new { message = "User is not associated with any active tenant" });
              
          var token = _jwtService.GenerateAccessToken(user.Id, user.Email, membership.TenantId, membership.Role.ToString().ToLower(), false);
          var refreshToken = _jwtService.GenerateRefreshToken();
          
          user.RefreshTokenHash = BCrypt.Net.BCrypt.HashPassword(refreshToken);
          user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(7);
          user.LastLoginAt = DateTime.UtcNow;
          
          await _db.SaveChangesAsync();
          
          return Ok(new { token, refreshToken, tenantId = membership.TenantId });
      }
  }
  ```

- [ ] **Step 3: Create Seed Method inside Program.cs**
  Modify `src/api/src/BaseWebApp.Api/Program.cs` to execute seed data if the database is empty:
  Insert before `app.Run()`:
  ```csharp
  using (var scope = app.Services.CreateScope())
  {
      var db = scope.ServiceProvider.GetRequiredService<BaseWebAppDbContext>();
      db.Database.EnsureCreated();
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
          db.SaveChanges();
      }
  }
  ```

- [ ] **Step 4: Run C# build and test migrations**
  Run: `dotnet build src/api/BaseWebApp.sln`
  Expected: SUCCESS

- [ ] **Step 5: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Api/Controllers/Global/TenantsController.cs src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs src/api/src/BaseWebApp.Api/Program.cs
  git commit -m "feat: add global tenants controller, auth controller, and database seeding"
  ```

---

### Task 6: Tenant Projects API Controller (CRUD for projects)

**Files:**
- Create: `src/api/src/BaseWebApp.Api/Controllers/Tenant/ProjectsController.cs`

**Interfaces:**
- Consumes: `BaseWebAppDbContext` and `ITenantContext`.
- Produces: CRUD endpoints `/api/v1/projects` which filter implicitly by `TenantId`.

- [ ] **Step 1: Create ProjectsController**
  Create `src/api/src/BaseWebApp.Api/Controllers/Tenant/ProjectsController.cs`:
  ```csharp
  using Microsoft.AspNetCore.Mvc;
  using Microsoft.AspNetCore.Authorization;
  using Microsoft.EntityFrameworkCore;
  using BaseWebApp.Infrastructure.Data;
  using BaseWebApp.Domain.Entities;
  using BaseWebApp.Domain.Enums;
  
  namespace BaseWebApp.Api.Controllers.Tenant;
  
  public record CreateProjectRequest(string Name, string? Description);
  public record UpdateProjectRequest(string Name, string? Description, string Status);
  
  [ApiController]
  [Route("api/v1/projects")]
  [Authorize(Policy = "TenantMember")]
  public class ProjectsController : ControllerBase
  {
      private readonly BaseWebAppDbContext _db;
      public ProjectsController(BaseWebAppDbContext db) => _db = db;
      
      [HttpGet]
      public async Task<IActionResult> GetAll()
      {
          var projects = await _db.Projects.AsNoTracking().ToListAsync();
          return Ok(projects);
      }
      
      [HttpGet("{id:guid}")]
      public async Task<IActionResult> GetById(Guid id)
      {
          var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id);
          if (project is null) return NotFound();
          return Ok(project);
      }
      
      [HttpPost]
      public async Task<IActionResult> Create([FromBody] CreateProjectRequest request)
      {
          if (string.IsNullOrWhiteSpace(request.Name))
              return BadRequest(new { message = "Project Name is required" });
              
          var project = new Project
          {
              Id = Guid.NewGuid(),
              Name = request.Name,
              Description = request.Description,
              Status = ProjectStatus.Active
          };
          
          _db.Projects.Add(project);
          await _db.SaveChangesAsync();
          
          return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
      }
      
      [HttpPut("{id:guid}")]
      public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProjectRequest request)
      {
          var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id);
          if (project is null) return NotFound();
          
          if (!Enum.TryParse<ProjectStatus>(request.Status, true, out var status))
              return BadRequest(new { message = "Invalid project status" });
              
          project.Name = request.Name;
          project.Description = request.Description;
          project.Status = status;
          
          await _db.SaveChangesAsync();
          return Ok(project);
      }
      
      [HttpDelete("{id:guid}")]
      public async Task<IActionResult> Delete(Guid id)
      {
          var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id);
          if (project is null) return NotFound();
          
          _db.Projects.Remove(project);
          await _db.SaveChangesAsync();
          return NoContent();
      }
  }
  ```

- [ ] **Step 2: Run C# build**
  Run: `dotnet build src/api/BaseWebApp.sln`
  Expected: SUCCESS

- [ ] **Step 3: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Api/Controllers/Tenant/ProjectsController.cs
  git commit -m "feat: add tenant projects CRUD api controller"
  ```

---

### Task 7: Frontend Web Bootstrapping & Client Setup

**Files:**
- Create: `src/web/package.json`
- Create: `src/web/lib/api-client.ts`
- Create: `src/web/lib/tenant-utils.ts`
- Create: `src/web/context/tenant-provider.tsx`
- Create: `src/web/app/layout.tsx`

**Interfaces:**
- Consumes: Backend HTTP endpoints (`/api/v1/auth/login`, `/api/v1/tenants/lookup`).
- Produces: Frontend Next.js configurations, API client, and Tenant React context.

- [ ] **Step 1: Scaffold Next.js in `src/web`**
  Run command:
  ```bash
  npx -y create-next-app@latest src/web --ts --tailwind --eslint --app --src-dir false --import-alias "@/*" --use-npm
  ```
  Expected: Scaffold completes.

- [ ] **Step 2: Install dependencies**
  Run commands:
  ```bash
  cd src/web
  npm install zustand react-hook-form zod @hookform/resolvers lucide-react class-variance-authority clsx tailwind-merge
  ```

- [ ] **Step 3: Write tenant-utils.ts and api-client.ts**
  Create `src/web/lib/tenant-utils.ts`:
  ```typescript
  export function getCurrentTenantIdentification(): string | null {
    if (typeof window === 'undefined') return null;
    const hostname = window.location.hostname;
    if (hostname === 'localhost' || hostname === '127.0.0.1') return null;
    return hostname;
  }
  ```
  Create `src/web/lib/api-client.ts`:
  ```typescript
  const API_URL = "http://localhost:5000/api/v1";
  
  export class ApiError extends Error {
    constructor(public status: number, message: string) {
      super(message);
    }
  }
  
  async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
    const headers = new Headers(options.headers);
    if (typeof window !== 'undefined') {
      const token = localStorage.getItem("auth-token");
      if (token) headers.set("Authorization", `Bearer ${token}`);
    }
    headers.set("Content-Type", "application/json");
    
    const response = await fetch(`${API_URL}${path}`, { ...options, headers });
    if (!response.ok) {
      const errText = await response.text();
      throw new ApiError(response.status, errText || response.statusText);
    }
    if (response.status === 204) return null as any;
    return response.json();
  }
  
  export const api = {
    get: <T>(path: string) => request<T>(path),
    post: <T>(path: string, body: any) => request<T>(path, { method: "POST", body: JSON.stringify(body) }),
    put: <T>(path: string, body: any) => request<T>(path, { method: "PUT", body: JSON.stringify(body) }),
    delete: <T>(path: string) => request<T>(path, { method: "DELETE" }),
  };
  ```

- [ ] **Step 4: Create TenantProvider**
  Create `src/web/context/tenant-provider.tsx`:
  ```typescript
  'use client';
  import React, { createContext, useContext, useEffect, useState } from 'react';
  import { api, ApiError } from '@/lib/api-client';
  import { getCurrentTenantIdentification } from '@/lib/tenant-utils';
  
  interface Tenant {
    id: string;
    name: string;
    identification: string;
  }
  
  interface TenantContextValue {
    currentTenant: Tenant | null;
    isLoading: boolean;
    error: string | null;
  }
  
  const TenantContext = createContext<TenantContextValue | undefined>(undefined);
  
  export function useTenant() {
    const context = useContext(TenantContext);
    if (!context) throw new Error('useTenant must be used within TenantProvider');
    return context;
  }
  
  export function TenantProvider({ children }: { children: React.ReactNode }) {
    const [currentTenant, setCurrentTenant] = useState<Tenant | null>(null);
    const [isLoading, setIsLoading] = useState(true);
    const [error, setError] = useState<string | null>(null);
    
    useEffect(() => {
      const identification = getCurrentTenantIdentification();
      if (!identification) {
        setIsLoading(false);
        return;
      }
      
      api.get<Tenant>(`/tenants/lookup?identification=${identification}`)
        .then((tenant) => {
          setCurrentTenant(tenant);
          setIsLoading(false);
        })
        .catch((err) => {
          setError(err instanceof ApiError && err.status === 404 
            ? `Tenant "${identification}" not found` 
            : "Failed to resolve tenant");
          setIsLoading(false);
        });
    }, []);
    
    if (error) {
      return (
        <div className="flex h-screen flex-col items-center justify-center bg-gray-50 text-gray-800">
          <h1 className="text-3xl font-bold">Access Denied</h1>
          <p className="text-red-500 mt-2">{error}</p>
        </div>
      );
    }
    
    return (
      <TenantContext.Provider value={{ currentTenant, isLoading, error }}>
        {children}
      </TenantContext.Provider>
    );
  }
  ```

- [ ] **Step 5: Hook TenantProvider to Layout**
  Modify `src/web/app/layout.tsx` to wrap the children:
  ```typescript
  import { TenantProvider } from '@/context/tenant-provider';
  import './globals.css';
  export default function RootLayout({ children }: { children: React.ReactNode }) {
    return (
      <html lang="en">
        <body>
          <TenantProvider>
            {children}
          </TenantProvider>
        </body>
      </html>
    );
  }
  ```

- [ ] **Step 6: Run frontend lint & build**
  Run: `npm run build` from `src/web`
  Expected: SUCCESS

- [ ] **Step 7: Commit**
  ```bash
  git add src/web/
  git commit -m "feat: bootstrap frontend Next.js project with tenant and api client utilities"
  ```

---

### Task 8: Frontend Pages, Login, & CRUD UI

**Files:**
- Create: `src/web/app/login/page.tsx`
- Create: `src/web/app/projects/page.tsx`
- Create: `src/web/app/projects/new/page.tsx`
- Create: `src/web/app/projects/[id]/edit/page.tsx`

**Interfaces:**
- Consumes: API endpoints (`/auth/login`, `/projects`) and TenantProvider.
- Produces: User-facing Dashboard shell, Projects Lists, and Project creation/edit forms.

- [ ] **Step 1: Write Login Page**
  Create `src/web/app/login/page.tsx`:
  ```typescript
  'use client';
  import { useForm } from 'react-hook-form';
  import { useState } from 'react';
  import { api } from '@/lib/api-client';
  import { useTenant } from '@/context/tenant-provider';
  
  export default function LoginPage() {
    const { register, handleSubmit } = useForm();
    const { currentTenant } = useTenant();
    const [error, setError] = useState<string | null>(null);
    
    const onSubmit = async (data: any) => {
      try {
        const res: any = await api.post('/auth/login', data);
        localStorage.setItem("auth-token", res.token);
        window.location.href = "/projects";
      } catch (err: any) {
        setError(err.message || "Invalid credentials");
      }
    };
    
    return (
      <div className="flex h-screen items-center justify-center bg-gray-50">
        <form onSubmit={handleSubmit(onSubmit)} className="w-96 rounded-xl bg-white p-8 shadow-md border border-gray-100">
          <h2 className="text-2xl font-bold text-gray-800">Sign In</h2>
          <p className="text-sm text-gray-500 mb-6">{currentTenant ? currentTenant.name : "Platform Portal"}</p>
          {error && <p className="text-red-500 text-sm mb-4">{error}</p>}
          
          <div className="mb-4">
            <label className="block text-sm font-medium text-gray-700">Email</label>
            <input type="email" {...register("email", { required: true })} className="mt-1 w-full rounded-md border p-2 text-black" />
          </div>
          <div className="mb-6">
            <label className="block text-sm font-medium text-gray-700">Password</label>
            <input type="password" {...register("password", { required: true })} className="mt-1 w-full rounded-md border p-2 text-black" />
          </div>
          
          <button type="submit" className="w-full rounded-md bg-blue-600 p-2 text-white font-semibold hover:bg-blue-700">Sign In</button>
        </form>
      </div>
    );
  }
  ```

- [ ] **Step 2: Write Projects list Page**
  Create `src/web/app/projects/page.tsx`:
  ```typescript
  'use client';
  import { useEffect, useState } from 'react';
  import { api } from '@/lib/api-client';
  
  interface Project {
    id: string;
    name: string;
    description: string;
    status: number;
  }
  
  export default function ProjectsPage() {
    const [projects, setProjects] = useState<Project[]>([]);
    
    useEffect(() => {
      api.get<Project[]>('/projects').then(setProjects);
    }, []);
    
    return (
      <div className="min-h-screen bg-gray-50 p-8 text-black">
        <div className="mx-auto max-w-4xl bg-white rounded-xl shadow-sm border border-gray-100 p-6">
          <div className="flex justify-between items-center mb-6">
            <h1 className="text-2xl font-bold">Projects</h1>
            <a href="/projects/new" className="rounded-md bg-blue-600 px-4 py-2 text-white font-semibold hover:bg-blue-700">New Project</a>
          </div>
          
          <ul className="divide-y divide-gray-200">
            {projects.map((p) => (
              <li key={p.id} className="py-4 flex justify-between items-center">
                <div>
                  <h3 className="font-semibold">{p.name}</h3>
                  <p className="text-sm text-gray-500">{p.description}</p>
                </div>
                <a href={`/projects/${p.id}/edit`} className="text-blue-600 hover:underline">Edit</a>
              </li>
            ))}
          </ul>
        </div>
      </div>
    );
  }
  ```

- [ ] **Step 3: Write Project Form Pages (New and Edit)**
  Create `src/web/app/projects/new/page.tsx`:
  ```typescript
  'use client';
  import { useForm } from 'react-hook-form';
  import { api } from '@/lib/api-client';
  
  export default function NewProjectPage() {
    const { register, handleSubmit } = useForm();
    const onSubmit = async (data: any) => {
      await api.post('/projects', data);
      window.location.href = "/projects";
    };
    return (
      <div className="min-h-screen bg-gray-50 p-8 text-black">
        <form onSubmit={handleSubmit(onSubmit)} className="mx-auto max-w-md bg-white rounded-xl p-6 shadow-sm border border-gray-100">
          <h2 className="text-xl font-bold mb-4">Create Project</h2>
          <div className="mb-4">
            <label className="block text-sm font-medium">Name</label>
            <input {...register("name", { required: true })} className="w-full border rounded-md p-2 mt-1" />
          </div>
          <div className="mb-6">
            <label className="block text-sm font-medium">Description</label>
            <textarea {...register("description")} className="w-full border rounded-md p-2 mt-1" />
          </div>
          <button type="submit" className="w-full bg-blue-600 text-white rounded-md p-2 font-semibold">Save Project</button>
        </form>
      </div>
    );
  }
  ```
  Create `src/web/app/projects/[id]/edit/page.tsx`:
  ```typescript
  'use client';
  import { useForm } from 'react-hook-form';
  import { useEffect } from 'react';
  import { api } from '@/lib/api-client';
  
  export default function EditProjectPage({ params }: { params: { id: string } }) {
    const { register, handleSubmit, reset } = useForm();
    
    useEffect(() => {
      api.get(`/projects/${params.id}`).then(reset);
    }, [params.id, reset]);
    
    const onSubmit = async (data: any) => {
      await api.put(`/projects/${params.id}`, { name: data.name, description: data.description, status: "Active" });
      window.location.href = "/projects";
    };
    
    return (
      <div className="min-h-screen bg-gray-50 p-8 text-black">
        <form onSubmit={handleSubmit(onSubmit)} className="mx-auto max-w-md bg-white rounded-xl p-6 shadow-sm border border-gray-100">
          <h2 className="text-xl font-bold mb-4">Edit Project</h2>
          <div className="mb-4">
            <label className="block text-sm font-medium">Name</label>
            <input {...register("name", { required: true })} className="w-full border rounded-md p-2 mt-1" />
          </div>
          <div className="mb-6">
            <label className="block text-sm font-medium">Description</label>
            <textarea {...register("description")} className="w-full border rounded-md p-2 mt-1" />
          </div>
          <button type="submit" className="w-full bg-blue-600 text-white rounded-md p-2 font-semibold">Update Project</button>
        </form>
      </div>
    );
  }
  ```

- [ ] **Step 4: Verify Frontend Build**
  Run: `npm run build` from `src/web`
  Expected: Build succeeds.

- [ ] **Step 5: Commit**
  ```bash
  git add src/web/app/
  git commit -m "feat: add login page and Projects CRUD UI views"
  ```
