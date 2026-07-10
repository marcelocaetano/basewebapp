# Platform Administration Design Specification

This document defines the architecture and design for bringing Platform Administration features from BuilderDash into the BaseWebApp project.

## Goal Description
We want to establish platform-wide administration capabilities in BaseWebApp. This allows a specialized group of users ("Platform Admins") to manage platform-wide access, list all administrators, promote existing users, create new platform admins, and manage their tenant memberships. We will implement a complete, end-to-end integration using a MySQL database and Next.js / React 19 frontend utilizing shadcn UI components.

---

## 1. System Architecture

```mermaid
graph TD
    User["Client Browser"] -->|Requests| NextJS["Next.js App Router (Port 3000)"]
    NextJS -->|API Requests with Bearer JWT| BE["ASP.NET Core Web API (Port 5500)"]
    BE -->|Query/Command| DB[("MySQL Database")]
    
    subgraph backend ["BaseWebApp.Api / Infrastructure / Domain"]
        BE -->|Middleware| TM["TenantMiddleware (Impersonation)"]
        BE -->|Controllers| PAC["PlatformAdminsController"]
        BE -->|Controllers| UC["UsersController"]
        BE -->|Controllers| TC["TenantsController"]
        PAC -->|Context| DBC["BaseWebAppDbContext"]
    end
```

### Key Capabilities
1. **Dynamic Authentication**: When a user logs in, the backend checks the `PlatformAdmins` table. If there is an active record for the user, it adds the claim `"isPlatformAdmin": "true"` to the JWT.
2. **Impersonation**: The `TenantMiddleware` allows a Platform Admin to pass an `X-Tenant-Id` header to access tenant-scoped resources.
3. **Database Seeding**: During development, a separate Platform Admin user (`admin@basewebapp.com`) will be seeded in the database.
4. **Shadcn UI Setup**: Bring shadcn UI components from BuilderDash into the BaseWebApp frontend.

---

## 2. Database Schema & Domain Entities

### PlatformAdmin Status Enum
Path: `src/api/src/BaseWebApp.Domain/Enums/PlatformAdminStatus.cs`
```csharp
namespace BaseWebApp.Domain.Enums;

public enum PlatformAdminStatus
{
    Active = 0,
    Revoked = 1
}
```

### PlatformAdmin Entity
Path: `src/api/src/BaseWebApp.Domain/Entities/PlatformAdmin.cs`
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

    // Navigation
    public Person Person { get; set; } = null!;
}
```

### Person Update
Path: `src/api/src/BaseWebApp.Domain/Entities/Person.cs`
Add the following property:
```csharp
public PlatformAdmin? PlatformAdmin { get; set; }
```

### DbContext Mapping
Path: `src/api/src/BaseWebApp.Infrastructure/Data/BaseWebAppDbContext.cs`
```csharp
public DbSet<PlatformAdmin> PlatformAdmins => Set<PlatformAdmin>();

// Inside OnModelCreating:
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

---

## 3. Backend Endpoints

### Seeding (Program.cs)
Create a separate platform admin:
* Email: `admin@basewebapp.com`
* Username: `adminuser`
* Password: `AdminPassword123`
* Active `PlatformAdmin` record linked to the Person.

### PlatformAdminsController
Path: `src/api/src/BaseWebApp.Api/Controllers/Global/PlatformAdminsController.cs`
* `GET /api/v1/platform-admins` (Get all platform admins)
* `POST /api/v1/platform-admins` (Promote/Grant access - `GrantPlatformAdminRequest(string UserId, string? Notes)`)
* `POST /api/v1/platform-admins/{id}/revoke` (Revoke access)
* `GET /api/v1/platform-admins/{id}/memberships` (Get admin's memberships)
* `POST /api/v1/platform-admins/{id}/memberships` (Add to tenant - `AddPlatformAdminMembershipRequest(string TenantId, string Role)`)
* `DELETE /api/v1/platform-admins/{id}/memberships/{membershipId}` (Remove from tenant)

### UsersController
Path: `src/api/src/BaseWebApp.Api/Controllers/Global/UsersController.cs`
* `GET /api/v1/users` (Get all registered users who aren't currently platform admins)

### TenantsController
Path: `src/api/src/BaseWebApp.Api/Controllers/Global/TenantsController.cs`
* `GET /api/v1/tenants` (Lists active tenants)

---

## 4. Frontend Architecture

### Dependencies
Run: `npm i @radix-ui/react-dialog @radix-ui/react-select @radix-ui/react-slot @radix-ui/react-label @radix-ui/react-tabs @radix-ui/react-separator sonner date-fns`

### Utils Setup
Path: `src/web/lib/utils.ts`
```typescript
import { clsx, type ClassValue } from "clsx"
import { twMerge } from "tailwind-merge"

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs))
}
```

### Imported UI Components (`src/web/components/ui/`)
Copy the following files from BuilderDash:
* `button.tsx`
* `badge.tsx`
* `card.tsx`
* `table.tsx`
* `alert-dialog.tsx`
* `select.tsx`
* `input.tsx`
* `label.tsx`
* `textarea.tsx`
* `tabs.tsx`
* `separator.tsx`

### API Client Additions
Expose the platform-admins APIs in `src/web/lib/api-client.ts` matching builderdash signatures.

### Zustand Stores
* `auth-store.ts`: Parse JWT client-side using `parseJwt` to check `isPlatformAdmin` and store active tenant.
* `platform-admins-store.ts`: Manage lists of platform admins, grant/revoke actions.
* `tenants-store.ts`: Fetch tenants list.
* `user-accounts-store.ts`: Fetch registered user accounts.

### Frontend Routes
* `/platform/admins/page.tsx`: Main table showing administrators.
* `/platform/admins/[id]/page.tsx`: View memberships, associate with tenants.
* `/platform/admins/new/page.tsx`: Promote users.

---

## 5. Verification Plan

### Automated Verification
* Run backend tests `dotnet test` (all 23 tests should pass).
* Run `npm run build` from `src/web/` to verify frontend builds cleanly without TypeScript or React errors.

### Manual Verification
1. Log in as `admin@basewebapp.com` / `AdminPassword123` to test platform portal redirects.
2. View Platform Admin portal, view administrators list.
3. Promote an existing user to platform admin.
4. Add the platform admin to a different tenant and revoke access.
