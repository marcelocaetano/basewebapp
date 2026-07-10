# Platform Administration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement platform-wide administration capabilities (Platform Admins management and tenant memberships management) with end-to-end MySQL database persistence and Next.js frontend pages utilizing shadcn UI components.

**Architecture:** 
1. Add `PlatformAdmin` entity and migration to backend database.
2. Implement backend REST controllers for platform admins, users (list), and tenants (list).
3. Set up shadcn UI components and utility helpers in Next.js web client.
4. Build Platform Admins listing, details (memberships), and new admin screens, protected by PlatformAdmin role policy.

**Tech Stack:** ASP.NET Core 10, Entity Framework Core 10, MySQL, React 19, Next.js 16 (App Router), Zustand, Tailwind CSS v4, Radix UI.

## Global Constraints
- Target backend namespace: `BaseWebApp`
- Target frontend directory: `src/web`
- Database: MySQL running on port 3306

---

### Task 1: Database Entities & Context Setup

**Files:**
- Create: `src/api/src/BaseWebApp.Domain/Enums/PlatformAdminStatus.cs`
- Create: `src/api/src/BaseWebApp.Domain/Entities/PlatformAdmin.cs`
- Modify: `src/api/src/BaseWebApp.Domain/Entities/Person.cs`
- Modify: `src/api/src/BaseWebApp.Infrastructure/Data/BaseWebAppDbContext.cs`

**Interfaces:**
- Consumes: None
- Produces: `PlatformAdmin` DbSet, schema config, navigation properties.

- [ ] **Step 1: Create PlatformAdminStatus enum**
  Create `src/api/src/BaseWebApp.Domain/Enums/PlatformAdminStatus.cs`:
  ```csharp
  namespace BaseWebApp.Domain.Enums;

  public enum PlatformAdminStatus
  {
      Active = 0,
      Revoked = 1
  }
  ```

- [ ] **Step 2: Create PlatformAdmin entity**
  Create `src/api/src/BaseWebApp.Domain/Entities/PlatformAdmin.cs`:
  ```csharp
  using System;
  using BaseWebApp.Domain.Enums;
  using BaseWebApp.Domain.Interfaces;

  namespace BaseWebApp.Domain.Entities;

  public class PlatformAdmin : IAuditableEntity
  {
      public Guid Id { get; set; }
      public Guid PersonId { get; set; }
      public PlatformAdminStatus Status { get; set; } = PlatformAdminStatus.Active;
      public string CreatedBy { get; set; } = string.Empty;
      public string? RevokedBy { get; set; }
      public DateTime? RevokedAt { get; set; }
      public string? Notes { get; set; }
      
      public DateTime CreatedAt { get; set; }
      public DateTime UpdatedAt { get; set; }

      public Person Person { get; set; } = null!;
  }
  ```

- [ ] **Step 3: Update Person entity**
  Modify `src/api/src/BaseWebApp.Domain/Entities/Person.cs` to add the navigation property:
  ```csharp
  public PlatformAdmin? PlatformAdmin { get; set; }
  ```

- [ ] **Step 4: Update BaseWebAppDbContext mapping**
  Modify `src/api/src/BaseWebApp.Infrastructure/Data/BaseWebAppDbContext.cs` to declare the DbSet and configure the one-to-one relationship inside `OnModelCreating`:
  ```csharp
  // Under public DbSet<Project> Projects ...
  public DbSet<PlatformAdmin> PlatformAdmins => Set<PlatformAdmin>();
  
  // Under base.OnModelCreating(modelBuilder);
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
  ```

- [ ] **Step 5: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Domain/ src/api/src/BaseWebApp.Infrastructure/Data/BaseWebAppDbContext.cs
  git commit -m "feat(api): add PlatformAdmin entity and database mapping"
  ```

---

### Task 2: EF Core Migration & Seeding Setup

**Files:**
- Modify: `src/api/src/BaseWebApp.Api/Program.cs`
- Create: Migration files via `dotnet ef` CLI

**Interfaces:**
- Consumes: `PlatformAdmin` Entity
- Produces: Updated database tables, seeded Platform Admin user (`admin@basewebapp.com`).

- [ ] **Step 1: Add migration**
  Run from `src/api`:
  ```bash
  dotnet ef migrations add AddPlatformAdmins --project src/BaseWebApp.Infrastructure/ --startup-project src/BaseWebApp.Api/
  ```
  Expected: Successful migration creation.

- [ ] **Step 2: Update Database Seeding**
  Modify `src/api/src/BaseWebApp.Api/Program.cs` to seed a separate Platform Admin user `admin@basewebapp.com` (password `AdminPassword123`):
  ```csharp
  // Inside the if (!db.Tenants.Any()) block, add seeding for Platform Admin user:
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

  db.People.Add(adminPerson);
  db.UserAccounts.Add(adminUser);
  db.PlatformAdmins.Add(platformAdmin);
  ```

- [ ] **Step 3: Run Database Update**
  Apply the migrations to local MySQL:
  ```bash
  dotnet ef database update --project src/BaseWebApp.Infrastructure/ --startup-project src/BaseWebApp.Api/
  ```
  Expected: Command executes and updates database.

- [ ] **Step 4: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Infrastructure/Migrations/ src/api/src/BaseWebApp.Api/Program.cs
  git commit -m "feat(api): add AddPlatformAdmins migration and seed platform admin user"
  ```

---

### Task 3: Auth Controller Claim Resolution

**Files:**
- Modify: `src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs`

**Interfaces:**
- Consumes: `PlatformAdmin` navigation relation
- Produces: JWT access tokens with `"isPlatformAdmin"` claim true/false based on database state.

- [ ] **Step 1: Update AuthController login query and GenerateAccessToken call**
  Modify `src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs`:
  Eager-load `PlatformAdmin` in `Login`:
  ```csharp
  // Replace the user query:
  var user = await _db.UserAccounts
      .IgnoreQueryFilters()
      .Include(u => u.Person)
          .ThenInclude(p => p.Memberships)
      .Include(u => u.Person)
          .ThenInclude(p => p.PlatformAdmin)
      .FirstOrDefaultAsync(u => u.Email == request.Email);
  ```
  Resolve and pass `isPlatformAdmin` parameter:
  ```csharp
  var isPlatformAdmin = user.Person?.PlatformAdmin?.Status == PlatformAdminStatus.Active;
  var token = _jwtService.GenerateAccessToken(user.Id, user.Email, membership.TenantId, membership.Role.ToString().ToLower(), isPlatformAdmin);
  ```

- [ ] **Step 2: Update AuthController refresh query and GenerateAccessToken call**
  Add eager-loading and claim resolution to `Refresh` method in `AuthController.cs`:
  ```csharp
  // Replace refresh user query:
  var user = await _db.UserAccounts
      .IgnoreQueryFilters()
      .Include(u => u.Person)
          .ThenInclude(p => p.Memberships)
      .Include(u => u.Person)
          .ThenInclude(p => p.PlatformAdmin)
      .FirstOrDefaultAsync(u => u.RefreshTokenHash == hashedRefreshToken);
  ```
  Resolve and pass `isPlatformAdmin` parameter:
  ```csharp
  var isPlatformAdmin = user.Person?.PlatformAdmin?.Status == PlatformAdminStatus.Active;
  var token = _jwtService.GenerateAccessToken(user.Id, user.Email, membership.TenantId, membership.Role.ToString().ToLower(), isPlatformAdmin);
  ```

- [ ] **Step 3: Verify Unit Tests**
  Run:
  ```bash
  dotnet test
  ```
  Expected: Build succeeds and all 23 tests pass.

- [ ] **Step 4: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs
  git commit -m "fix(api): populate isPlatformAdmin JWT token claim dynamically from DB"
  ```

---

### Task 4: Platform Admins & Tenants & Users Controllers

**Files:**
- Create: `src/api/src/BaseWebApp.Api/Controllers/Global/PlatformAdminsController.cs`
- Create: `src/api/src/BaseWebApp.Api/Controllers/Global/UsersController.cs`
- Modify: `src/api/src/BaseWebApp.Api/Controllers/Global/TenantsController.cs`

**Interfaces:**
- Consumes: Database contexts
- Produces: API REST endpoints under `api/v1/platform-admins`, `api/v1/users`, `api/v1/tenants`.

- [ ] **Step 1: Implement PlatformAdminsController**
  Create `src/api/src/BaseWebApp.Api/Controllers/Global/PlatformAdminsController.cs` with routes matching the design spec. Implement actions `GetAll`, `Grant`, `Revoke`, `GetMemberships`, `AddMembership`, `RemoveMembership`.
  
- [ ] **Step 2: Implement UsersController**
  Create `src/api/src/BaseWebApp.Api/Controllers/Global/UsersController.cs`:
  ```csharp
  using Microsoft.AspNetCore.Authorization;
  using Microsoft.AspNetCore.Mvc;
  using Microsoft.EntityFrameworkCore;
  using BaseWebApp.Infrastructure.Data;

  namespace BaseWebApp.Api.Controllers.Global;

  [ApiController]
  [Route("api/v1/users")]
  [Authorize(Policy = "PlatformAdmin")]
  public class UsersController : ControllerBase
  {
      private readonly BaseWebAppDbContext _db;
      public UsersController(BaseWebAppDbContext db) => _db = db;

      [HttpGet]
      public async Task<IActionResult> GetAll()
      {
          // Get all user accounts who are not active platform admins
          var adminPersonIds = await _db.PlatformAdmins
              .Where(pa => pa.Status == Domain.Enums.PlatformAdminStatus.Active)
              .Select(pa => pa.PersonId)
              .ToListAsync();

          var users = await _db.UserAccounts
              .IgnoreQueryFilters()
              .Include(u => u.Person)
              .Where(u => !adminPersonIds.Contains(u.PersonId))
              .ToListAsync();
              
          return Ok(users.Select(u => new {
              id = u.Id,
              username = u.Username,
              email = u.Email,
              firstName = u.Person?.FirstName,
              lastName = u.Person?.LastName
          }));
      }
  }
  ```

- [ ] **Step 3: Update TenantsController**
  Modify `src/api/src/BaseWebApp.Api/Controllers/Global/TenantsController.cs` to add the `GetAll` list endpoint:
  ```csharp
  [HttpGet]
  [Authorize(Policy = "PlatformAdmin")]
  public async Task<IActionResult> GetAll()
  {
      var tenants = await _db.Tenants.AsNoTracking()
          .OrderByDescending(t => t.CreatedAt)
          .ToListAsync();
      return Ok(tenants.Select(t => new {
          id = t.Id,
          name = t.Name,
          identification = t.Identification,
          status = t.Status.ToString().ToLower(),
          plan = t.Plan.ToString().ToLower()
      }));
  }
  ```

- [ ] **Step 4: Commit**
  ```bash
  git add src/api/src/BaseWebApp.Api/Controllers/Global/
  git commit -m "feat(api): implement platform admins, users, and tenants list controllers"
  ```

---

### Task 5: Frontend Shadcn UI Components & Utils Setup

**Files:**
- Create: `src/web/lib/utils.ts`
- Create: Component files under `src/web/components/ui/`
- Modify: `src/web/package.json`

**Interfaces:**
- Consumes: Lucide Icons, React Tailwind styles
- Produces: Shadcn UI elements (`Button`, `Badge`, `Card`, `Table`, `AlertDialog`, `Select`, `Input`, `Label`, `Textarea`, `Tabs`, `Separator`).

- [ ] **Step 1: Install frontend npm dependencies**
  Run from `src/web`:
  ```bash
  npm i @radix-ui/react-dialog @radix-ui/react-select @radix-ui/react-slot @radix-ui/react-label @radix-ui/react-tabs @radix-ui/react-separator sonner date-fns
  ```

- [ ] **Step 2: Create utils.ts**
  Create `src/web/lib/utils.ts` containing the `cn` function helper.

- [ ] **Step 3: Copy UI components from BuilderDash**
  Copy these UI components from `/Users/marcelo/Repos/builderdash/src/nextjs/components/ui/` to `src/web/components/ui/`:
  - `alert-dialog.tsx`
  - `badge.tsx`
  - `button.tsx`
  - `card.tsx`
  - `dialog.tsx`
  - `input.tsx`
  - `label.tsx`
  - `select.tsx`
  - `separator.tsx`
  - `table.tsx`
  - `tabs.tsx`
  - `textarea.tsx`
  
  Ensure all imports to `@/lib/utils` are resolved correctly.

- [ ] **Step 4: Commit**
  ```bash
  git add src/web/lib/utils.ts src/web/components/ui/
  git commit -m "feat(web): setup radix ui packages and copy shadcn UI components"
  ```

---

### Task 6: API Client & Zustand Stores Setup

**Files:**
- Modify: `src/web/lib/api-client.ts`
- Create: `src/web/store/auth-store.ts`
- Create: `src/web/store/platform-admins-store.ts`
- Create: `src/web/store/tenants-store.ts`
- Create: `src/web/store/user-accounts-store.ts`

**Interfaces:**
- Consumes: JWT parsing
- Produces: State management for authentication, platform admins, tenants lookup, and unregistered users.

- [ ] **Step 1: Update api-client.ts**
  Modify `src/web/lib/api-client.ts` to add typed methods for `platformAdminsApi` (`getAll`, `getMemberships`, `addMembership`, `removeMembership`, `grant`, `revoke`), `usersApi` (`getAll`), and `tenantsApi` (`getAll`).

- [ ] **Step 2: Create Auth Store**
  Create `src/web/store/auth-store.ts` to parse access token claims, check if `isPlatformAdmin` is true, and manage simple login/logout operations:
  ```typescript
  import { create } from 'zustand';

  interface User {
    id: string;
    email: string;
    isPlatformAdmin: boolean;
  }

  interface AuthState {
    currentUser: User | null;
    isPlatformAdmin: boolean;
    initialize: () => void;
    signOut: () => void;
  }

  function parseJwt(token: string) {
    try {
      const base64Url = token.split('.')[1];
      const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
      const jsonPayload = decodeURIComponent(atob(base64).split('').map(c => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2)).join(''));
      return JSON.parse(jsonPayload);
    } catch {
      return null;
    }
  }

  export const useAuthStore = create<AuthState>((set) => ({
    currentUser: null,
    isPlatformAdmin: false,
    initialize: () => {
      if (typeof window === 'undefined') return;
      const token = localStorage.getItem('auth-token');
      if (token) {
        const claims = parseJwt(token);
        if (claims) {
          const isAdm = claims.isPlatformAdmin === "true" || claims.isPlatformAdmin === true;
          set({
            currentUser: {
              id: claims.sub || claims.nameid || '',
              email: claims.email || '',
              isPlatformAdmin: isAdm
            },
            isPlatformAdmin: isAdm
          });
        }
      }
    },
    signOut: () => {
      localStorage.removeItem('auth-token');
      localStorage.removeItem('refresh-token');
      set({ currentUser: null, isPlatformAdmin: false });
    }
  }));
  ```

- [ ] **Step 3: Create Platform Admins Store**
  Create `src/web/store/platform-admins-store.ts` using Zustand to wrap API calls to `platformAdminsApi`.

- [ ] **Step 4: Create Tenants & User Accounts Stores**
  Create `src/web/store/tenants-store.ts` and `src/web/store/user-accounts-store.ts` using Zustand to wrap API calls for loading active tenants and users from the database.

- [ ] **Step 5: Commit**
  ```bash
  git add src/web/store/
  git commit -m "feat(web): implement auth, platform admins, tenants, and users Zustand stores"
  ```

---

### Task 7: Platform Admin Frontend Pages

**Files:**
- Create: `src/web/app/platform/admins/page.tsx`
- Create: `src/web/app/platform/admins/[id]/page.tsx`
- Create: `src/web/app/platform/admins/new/page.tsx`

**Interfaces:**
- Consumes: UI components, stores
- Produces: View screens for platform admins list, details page, and promote-new-admin wizard.

- [ ] **Step 1: Create Admins List Page**
  Create `src/web/app/platform/admins/page.tsx` displaying the table of platform admins, matching the premium BuilderDash UI design but utilizing the custom stores. Include Route Protection logic checking `isPlatformAdmin`.

- [ ] **Step 2: Create Admin Details Page**
  Create `src/web/app/platform/admins/[id]/page.tsx` displaying the administrator's details, memberships, and a dialog to associate them with new tenants. Protect route.

- [ ] **Step 3: Create Promote/Create Admin Page**
  Create `src/web/app/platform/admins/new/page.tsx` with tabs to invite/create a new user or select from the database search result list. Protect route.

- [ ] **Step 4: Commit**
  ```bash
  git add src/web/app/platform/admins/
  git commit -m "feat(web): add Platform Admins page, details, and creation wizard views"
  ```

---

### Task 8: Projects Shell Header & Navigation Integration

**Files:**
- Modify: `src/web/app/projects/page.tsx`

**Interfaces:**
- Consumes: `useAuthStore`
- Produces: Top header navigation bar showing tenant name, Platform Admin portal access link, and Sign Out action.

- [ ] **Step 1: Update Projects Page Layout**
  Modify `src/web/app/projects/page.tsx` to initialize `useAuthStore` on mount. Add a top-header panel inside the page container:
  - Display Active Tenant name (from context provider).
  - Display "Platform Admin Portal" link if `isPlatformAdmin` is true (routes to `/platform/admins`).
  - Display "Sign Out" button calling `authStore.signOut()` and routing to `/login`.

- [ ] **Step 2: Commit**
  ```bash
  git add src/web/app/projects/page.tsx
  git commit -m "feat(web): integrate header navigation with platform admin link and signout inside projects dashboard"
  ```

---

### Task 9: Verification, Build, & Integration Check

**Files:**
- Modify: `docs/superpowers/plans/2026-07-10-platform-admins.md`

**Interfaces:**
- Consumes: Full codebase
- Produces: Clean web build and successful test assertions.

- [ ] **Step 1: Verify the build**
  Run: `npm run build` inside `src/web/`
  Expected: Clean build without typescript or package resolution errors.

- [ ] **Step 2: Run all backend tests**
  Run: `dotnet test` from `src/api`
  Expected: All tests pass.

- [ ] **Step 3: Commit**
  ```bash
  git add docs/superpowers/plans/2026-07-10-platform-admins.md
  git commit -m "docs: finalize task items verification checkoff"
  ```
