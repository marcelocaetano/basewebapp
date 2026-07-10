# SaaS Base Web Application Design Specification

This document defines the design and architecture of the Base Web Application, serving as a foundation for new multi-tenant SaaS projects.

## Goal Description
The goal is to establish a robust, modern, and production-ready SaaS template with multi-tenancy support, user authentication, tenant membership management, and a demo tenant-scoped CRUD module. It mirrors the Clean Architecture pattern from BuilderDash, updated to run on a MySQL database, with a React 19 / Next.js 16 frontend located in the `src/web/` directory.

---

## 1. System Architecture

The project contains a frontend (`src/web`) and a backend (`src/api`) connected to MySQL running in a Docker container.

```mermaid
graph TD
    User["Client Browser"] -->|Subdomain hostname request| Nginx["Nginx Router / Local Host"]
    Nginx -->|Route to Client| FE["Web: Next.js 16 / React 19"]
    FE -->|API request with Bearer JWT| BE["Api: ASP.NET Core 10 Web API"]
    
    subgraph backend ["ASP.NET Core Clean Architecture"]
        BE -->|Depends on| App["BaseWebApp.Application"]
        App -->|Depends on| Dom["BaseWebApp.Domain"]
        BE -->|Depends on| Infra["BaseWebApp.Infrastructure"]
        Infra -->|Implements Interfaces & DB| Dom
    end
    
    Infra -->|Queries| MySQL[("MySQL Database")]
```

### Backend Structure (C# Projects)
- **`BaseWebApp.Domain`**: Defines entities, interfaces, value objects, and enums. Contains no dependencies on external frameworks or databases.
- **`BaseWebApp.Application`**: Business logic layer containing DTOs, validations (FluentValidation), and interfaces.
- **`BaseWebApp.Infrastructure`**: Implementation of database access via EF Core (MySQL), JWT services, token generation, and password hashing.
- **`BaseWebApp.Api`**: API controllers, custom middlewares (e.g. TenantMiddleware), request logging, exception handling, and application configuration.

### Frontend Structure (Next.js 16 App Directory)
- `src/web/app/`: Next.js pages and layouts.
  - `(auth)/`: Authentication pages (Sign In, Forgot Password, Reset Password).
  - `(main)/`: Shell with navigation sidebar for authenticated tenants. Includes pages for Projects, Team Members, and Settings.
- `src/web/store/`: Zustand stores for API state caching (Auth, Tenant, Projects, Members).
- `src/web/lib/`: Typed API client (`api-client.ts`), and helper utilities.
- `src/web/context/`: Tenant context provider (`tenant-provider.tsx`) to resolve and bootstrap the active tenant.

---

## 2. Multi-Tenancy & Database Schema

All data lives in a single MySQL database instance.

### Logical Schema Separation
* **Global Tables**: Stored in the same database but globally scoped.
  - `Tenants`: Holds client identity, subdomains, status, and subscription parameters.
  - `UserAccounts`: Stores user credential login info.
  - `People`: Decoupled contact and profile details for users.
  - `PlatformAdmins`: Identifies global administrators.
* **Tenant-Scoped Tables**: Scouped by a `TenantId` foreign key referencing the `Tenants` table.
  - `TenantMemberships`: Connects a `Person` to a `Tenant` with roles (`Admin`, `Member`, `External`).
  - `TenantSettings`: Category-based JSON settings config.
  - `Projects`: Demo tenant-scoped module.

### MySQL Database Schema (EF Core Code-First Mapping)
The generated SQL structure mapping via EF Core will look as follows:

```sql
-- Global Tables
CREATE TABLE `Tenants` (
    `Id` CHAR(36) NOT NULL,
    `Name` VARCHAR(255) NOT NULL,
    `Identification` VARCHAR(255) NOT NULL UNIQUE, -- e.g. company1.basewebapp.local
    `Status` INT NOT NULL,                          -- Pending=0, Active=1, Suspended=2, Deactivated=3
    `Plan` INT NOT NULL,                            -- Starter=0, Professional=1, Enterprise=2
    `LimitsJson` JSON NULL,                         -- Max users, projects, storage
    `UsageJson` JSON NULL,                          -- Current counts
    `CompanyJson` JSON NULL,                       -- Legal name, website, address details
    `CreatedAt` DATETIME(6) NOT NULL,
    `UpdatedAt` DATETIME(6) NOT NULL,
    `ActivatedAt` DATETIME(6) NULL,
    `SuspendedAt` DATETIME(6) NULL,
    `DeactivatedAt` DATETIME(6) NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `People` (
    `Id` CHAR(36) NOT NULL,
    `FirstName` VARCHAR(100) NOT NULL,
    `LastName` VARCHAR(100) NOT NULL,
    `Email` VARCHAR(255) NULL,
    `Phone` VARCHAR(50) NULL,
    `CreatedAt` DATETIME(6) NOT NULL,
    `UpdatedAt` DATETIME(6) NOT NULL,
    PRIMARY KEY (`Id`)
);

CREATE TABLE `UserAccounts` (
    `Id` CHAR(36) NOT NULL,
    `PersonId` CHAR(36) NOT NULL,
    `Username` VARCHAR(100) NOT NULL UNIQUE,
    `Email` VARCHAR(255) NOT NULL UNIQUE,
    `PasswordHash` VARCHAR(255) NOT NULL,
    `Status` INT NOT NULL,                          -- Active=0, Locked=1, Suspended=2
    `RefreshTokenHash` VARCHAR(255) NULL,
    `RefreshTokenExpiresAt` DATETIME(6) NULL,
    `PasswordResetTokenHash` VARCHAR(255) NULL,
    `PasswordResetTokenExpiresAt` DATETIME(6) NULL,
    `LastLoginAt` DATETIME(6) NULL,
    `CreatedAt` DATETIME(6) NOT NULL,
    `UpdatedAt` DATETIME(6) NOT NULL,
    PRIMARY KEY (`Id`),
    FOREIGN KEY (`PersonId`) REFERENCES `People` (`Id`) ON DELETE CASCADE
);

-- Tenant-Scoped Tables
CREATE TABLE `TenantMemberships` (
    `Id` CHAR(36) NOT NULL,
    `PersonId` CHAR(36) NOT NULL,
    `TenantId` CHAR(36) NOT NULL,
    `Role` INT NOT NULL,                            -- Admin=0, Member=1, External=2
    `Status` INT NOT NULL,                          -- Active=0, Suspended=1, Inactive=2
    `Department` VARCHAR(100) NULL,
    `JobTitle` VARCHAR(100) NULL,
    `JoinedAt` DATETIME(6) NULL,
    `CreatedAt` DATETIME(6) NOT NULL,
    `UpdatedAt` DATETIME(6) NOT NULL,
    PRIMARY KEY (`Id`),
    FOREIGN KEY (`PersonId`) REFERENCES `People` (`Id`) ON DELETE CASCADE,
    FOREIGN KEY (`TenantId`) REFERENCES `Tenants` (`Id`) ON DELETE CASCADE
);

CREATE TABLE `TenantSettings` (
    `Id` CHAR(36) NOT NULL,
    `TenantId` CHAR(36) NOT NULL,
    `Category` VARCHAR(100) NOT NULL,
    `SettingsJson` JSON NOT NULL,
    `CreatedAt` DATETIME(6) NOT NULL,
    `UpdatedAt` DATETIME(6) NOT NULL,
    PRIMARY KEY (`Id`),
    FOREIGN KEY (`TenantId`) REFERENCES `Tenants` (`Id`) ON DELETE CASCADE,
    UNIQUE INDEX `IX_TenantSettings_Tenant_Category` (`TenantId`, `Category`)
);

CREATE TABLE `Projects` (
    `Id` CHAR(36) NOT NULL,
    `TenantId` CHAR(36) NOT NULL,
    `Name` VARCHAR(255) NOT NULL,
    `Description` TEXT NULL,
    `Status` INT NOT NULL,                          -- Active=0, Completed=1, Archived=2
    `CreatedAt` DATETIME(6) NOT NULL,
    `UpdatedAt` DATETIME(6) NOT NULL,
    PRIMARY KEY (`Id`),
    FOREIGN KEY (`TenantId`) REFERENCES `Tenants` (`Id`) ON DELETE CASCADE
);
```

### Automatic Tenant Filtering (EF Core)
```csharp
public class BaseWebAppDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public BaseWebAppDbContext(DbContextOptions<BaseWebAppDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<TenantSettings> TenantSettings => Set<TenantSettings>();
    public DbSet<Project> Projects => Set<Project>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Configure tenant query filters
        modelBuilder.Entity<TenantMembership>().HasQueryFilter(m => m.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<TenantSettings>().HasQueryFilter(s => s.TenantId == _tenantContext.TenantId);
        modelBuilder.Entity<Project>().HasQueryFilter(p => p.TenantId == _tenantContext.TenantId);
    }
}
```

---

## 3. Authentication & Tenant Middleware Flow

### Tenant Resolution Middleware
1. HTTP request hits `TenantMiddleware`.
2. Extract the user's claims from the `Authorization: Bearer <token>` JWT.
3. Read the `tenantId` claim from the JWT.
4. If a platform admin is impersonating, read `X-Tenant-Id` header.
5. Apply the parsed `Guid` to `ITenantContext.SetTenantId()`.
6. Log execution with Serilog.

```mermaid
sequenceDiagram
    participant FE as "Frontend (Web)"
    participant TM as "TenantMiddleware"
    participant TC as "ITenantContext"
    participant DB as "DbContext (EF Core)"
    
    FE->>TM: GET /api/v1/projects with JWT
    TM->>TM: Extract tenantId claim from JWT
    TM->>TC: SetTenantId(guid)
    TM->>DB: Process Request (Query Projects)
    DB->>DB: Apply Query Filter
    DB-->>FE: Return filtered Projects list
```

---

## 4. Verification Plan

### Automated Tests
* We will implement unit and integration tests inside a `tests/` directory under `src/api/` (using `xUnit` and `FluentAssertions`).
* API integration tests will mock `ITenantContext` to verify query filters work and return only tenant-specific records.

### Manual Verification
1. Spin up MySQL with Docker:
   ```bash
   docker-compose up -d
   ```
2. Apply migrations and seed the database:
   ```bash
   dotnet ef database update --project src/BaseWebApp.Infrastructure/ --startup-project src/BaseWebApp.Api/
   ```
3. Start the API backend:
   ```bash
   dotnet run --project src/BaseWebApp.Api/
   ```
4. Start the Next.js frontend:
   ```bash
   cd src/web && npm run dev
   ```
5. Map `demo.basewebapp.local` and `admin.basewebapp.local` to `127.0.0.1` in `/etc/hosts`.
6. Open browser at `http://demo.basewebapp.local:3000` to verify:
   - Dynamic tenant lookup.
   - User Login and JWT issuance.
   - Creation, updating, and viewing of Projects (retaining isolation between tenants).
