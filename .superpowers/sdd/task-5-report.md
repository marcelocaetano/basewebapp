# Task 5 Report: Authentication Controllers & Public Tenant Lookup Controllers

## Objective
Implement public tenant lookup endpoints, authentication routes (login), and an automatic database seeding routine in the application start-up sequence to bootstrap a default tenant and administrator user when the database is empty.

## Implementation Details

### 1. Created Files
- [TenantsController.cs](file:///Users/marcelo/Repos/basewebapp/src/api/src/BaseWebApp.Api/Controllers/Global/TenantsController.cs):
  - Exposes `GET /api/v1/tenants/lookup`.
  - Decorated with `[AllowAnonymous]` to resolve tenant settings/existence prior to login.
  - Queries `BaseWebAppDbContext.Tenants` for an active tenant matching the identification hostname, returning its `Id`, `Name`, and `Identification`.
- [AuthController.cs](file:///Users/marcelo/Repos/basewebapp/src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs):
  - Exposes `POST /api/v1/auth/login` receiving `Email` and `Password`.
  - Verifies user existence, checks password hashes using BCrypt, and checks for an active tenant membership.
  - Generates JWT Access Tokens and Refresh Tokens via `IJwtService`.
  - Encrypts and persists the Refresh Token hash, expiry time, and last login timestamp on the `UserAccount`.
  - Note: Used `StatusCode(403, ...)` rather than `Forbid(...)` to support returning custom JSON payload explaining why the user was forbidden (e.g. not associated with an active tenant).

### 2. Modified Files
- [Program.cs](file:///Users/marcelo/Repos/basewebapp/src/api/src/BaseWebApp.Api/Program.cs):
  - Imported `BaseWebApp.Domain.Entities` and `BaseWebApp.Domain.Enums` namespaces.
  - Added a scoped database seeding block before `app.Run();`.
  - Bootstraps the DB with `EnsureCreated()`.
  - Seeds a default active tenant (`Demo Company` / `demo.basewebapp.local`), a default person (`John Doe` / `demo@basewebapp.com`), a default user account (`demouser` / `DemoPassword123` hashed via BCrypt), and an active `Admin` tenant membership.

## Verification
- **Compilation**: Compiled cleanly using `dotnet build src/api/BaseWebApp.sln`.
  - **Result**: Successful (0 warnings, 0 errors).
- **Unit Tests**: Executed `dotnet test src/api/BaseWebApp.sln`.
  - **Result**: Passed! (8 passed, 0 failed, 0 skipped).

## Commits Created
- **Commit SHA**: `321edd1611ce38aa94ebd7bf366e4f6e76cba4f9`
- **Message**: `feat: add global tenants controller, auth controller, and database seeding`

## Concerns / Next Steps
- Configuration for CORS and authentication/signing keys should be extracted to appsettings/secrets in production environments.

---

## Fixes for Review Findings

Implemented the fixes for the Task 5 review findings:

### 1. Fix Actions
- **Missing Auth Refresh Endpoint**: Implemented `POST /api/v1/auth/refresh` on [AuthController.cs](file:///Users/marcelo/Repos/basewebapp/src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs) using standard access/refresh token rotation.
- **Ignore Query Filters in Login & Refresh**: Added `.IgnoreQueryFilters()` to the user query in both the `Login` and `Refresh` actions.
- **Enforce Tenant Boundaries**: Explicitly validated that the user has an active membership matching the resolved `_tenantContext.TenantId` in `Login` and `Refresh`. For localhost/127.0.0.1 (where `TenantId` is null), fall back to the first active membership. Return `403 Forbidden` (`StatusCode(403, ...)`) if no membership matches.
- **Use SHA-256 for Refresh Tokens**: Added `ComputeSha256Hash` helper in [AuthController.cs](file:///Users/marcelo/Repos/basewebapp/src/api/src/BaseWebApp.Api/Controllers/Auth/AuthController.cs) to hash refresh tokens before database comparison and storage using SHA-256 (instead of BCrypt).
- **Seeding block database migrations**: Replaced `db.Database.EnsureCreated();` with `db.Database.Migrate();` in [Program.cs](file:///Users/marcelo/Repos/basewebapp/src/api/src/BaseWebApp.Api/Program.cs).
- **Tests Added**: Added unit tests in [AuthTests.cs](file:///Users/marcelo/Repos/basewebapp/src/api/tests/BaseWebApp.UnitTests/AuthTests.cs) covering:
  - `TenantsController.PublicLookup` (successful lookup and not found).
  - `AuthController.Login` (successful login, invalid credentials, and boundary check for mismatched tenant host).
  - `AuthController.Refresh` (successful refresh and invalid/expired refresh token).

### 2. Verification
Compiled cleanly with `dotnet build` and ran all 15 unit tests successfully.

**Test Execution Output:**
```
Test run for /Users/marcelo/Repos/basewebapp/src/api/tests/BaseWebApp.UnitTests/bin/Debug/net10.0/BaseWebApp.UnitTests.dll (.NETCoreApp,Version=v10.0)
Passed!  - Failed:     0, Passed:    15, Skipped:     0, Total:    15, Duration: 1 s - BaseWebApp.UnitTests.dll (net10.0)
```

### 3. Commit Details
- **Commit SHA**: `9687d855bf7c6977e88480373ba2470609954d10`
- **Message**: `fix: implement Task 5 review findings for Auth refresh, SHA-256 tokens, tenant boundaries, and migration seeding`
