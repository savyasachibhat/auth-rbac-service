# Auth & RBAC Service

A standalone authentication/authorization API built with ASP.NET Core 10 and SQL Server (EF Core). Project 1 of a [backend portfolio](../../ROADMAP.md) focused on demonstrating backend depth rather than CRUD.

## What this demonstrates

- **JWT access tokens + rotating refresh tokens.** Access tokens are short-lived (15 min) and self-contained (roles/permissions are embedded as claims, so authorization never needs a DB round trip). Refresh tokens are long-lived (7 days), stored only as a SHA-256 hash, and rotated on every use — reusing an old refresh token after it's been rotated is rejected.
- **Role-based authorization** — `[Authorize(Roles = "Admin,Manager")]` on `GET /api/users`.
- **Policy-based authorization** — a custom `PermissionRequirement`/`PermissionAuthorizationHandler` checks a `permission` claim on the token (e.g. `users.delete`), independent of role name. See `DELETE /api/users/{id}`.
- **Resource-level (ownership) checks** — `GET/PUT /api/users/{id}` let a user act on their own record; acting on someone else's requires the `users.read`/`users.write` permission. This is enforced in the controller, not just role attributes.
- **Permissions decoupled from roles** — permissions (`users.read`, `users.write`, `users.delete`) are rows in the DB, mapped to roles via a join table, so access can change without a code deploy.

## Architecture decisions

- **Custom auth instead of ASP.NET Core Identity.** Identity hides most of the JWT/hashing/RBAC mechanics this project exists to demonstrate. Password hashing uses BCrypt directly; everything else (tokens, roles, permissions) is hand-rolled on purpose.
- **Permissions as JWT claims, not a DB lookup per request.** Keeps the hot path (every authorized request) stateless. The tradeoff: a permission change doesn't take effect for a user until their next login/refresh (their current access token still has the old claims) — acceptable for a 15-minute token lifetime.
- **Refresh tokens are hashed at rest.** Only the hash is stored; the raw value is returned to the client once and never persisted, so a DB leak doesn't hand out usable tokens.
- **EF Core InMemory for integration tests, SQL Server for everything else.** `Program.cs` checks `db.Database.IsRelational()` before deciding between `MigrateAsync()` (SQL Server) and `EnsureCreatedAsync()` (InMemory) so the same startup code seeds both correctly.

## Running locally

Requires the .NET 10 SDK. The default connection string in `appsettings.json` points at **SQL Server LocalDB** (`(localdb)\MSSQLLocalDB`), which ships with Visual Studio / SQL Server tooling on Windows and needs no separate setup — the app creates the database and applies migrations automatically on startup.

```bash
cd src/AuthRbac.Api
dotnet run
```

Swagger UI is available at `/swagger` in the Development environment. Use the "Authorize" button with just the raw access token (no `Bearer ` prefix needed — Swashbuckle adds it).

A demo admin account is seeded automatically:

| Email | Password |
|---|---|
| `admin@authrbac.local` | `Admin@12345` |

**Note:** the JWT secret key in `appsettings.json` is a placeholder. For anything beyond local experimentation, override it via `dotnet user-secrets set "Jwt:SecretKey" "<a long random value>"` or an environment variable — never commit a real secret.

## API

| Method | Route | Auth |
|---|---|---|
| POST | `/api/auth/register` | none |
| POST | `/api/auth/login` | none |
| POST | `/api/auth/refresh` | none (refresh token in body) |
| POST | `/api/auth/revoke` | none (refresh token in body) |
| GET | `/api/users/me` | any authenticated user |
| GET | `/api/users` | role `Admin` or `Manager` |
| GET | `/api/users/{id}` | self, or `users.read` permission |
| PUT | `/api/users/{id}` | self (name only), or `users.write` permission (also role/active-status) |
| DELETE | `/api/users/{id}` | `users.delete` permission |

## Tests

```bash
dotnet test
```

17 tests covering unit-level token/password-hashing logic and integration-level 200/401/403 behavior across the auth and RBAC endpoints, run against EF Core's InMemory provider via `WebApplicationFactory<Program>` (no SQL Server required to run the suite).

## EF Core migrations

The `dotnet-ef` CLI is pinned as a local tool (`dotnet-tools.json`) rather than installed globally:

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations add <Name> --project src/AuthRbac.Api --startup-project src/AuthRbac.Api --output-dir Data/Migrations
```

## Folder structure

```
backend/
  AuthRbac.slnx
  dotnet-tools.json
  src/AuthRbac.Api/
    Authorization/     # permission constants, policy requirement + handler
    Controllers/
    Data/               # DbContext, seeder, migrations
    Models/
      Entities/
      Dtos/
    Options/            # JwtOptions
    Services/            # password hashing, token generation
  tests/AuthRbac.Tests/
    Unit/
    Integration/
```

## Next steps (not yet done)

Docker, CI/CD (GitHub Actions), and a deployed live link are cross-cutting items planned for every project in the portfolio — see [ROADMAP.md](../../ROADMAP.md).
