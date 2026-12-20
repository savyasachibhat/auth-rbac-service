# Auth & RBAC Service

A login and permissions API built with ASP.NET Core 10 and SQL Server. This is project 1 of a [backend portfolio](../../ROADMAP.md). The goal is to show real backend skills, not just basic CRUD.

## What this project shows

- **Login tokens (JWT) plus refresh tokens.** The login token lasts 15 minutes and carries the user's roles and permissions inside it, so checking access never needs a database lookup. The refresh token lasts 7 days. It is saved in the database as a hash, not as plain text, and a new one is issued every time it is used — reusing an old refresh token is rejected.
- **Role-based access** — for example, only users with the `Admin` or `Manager` role can call `GET /api/users`.
- **Permission-based access** — some actions, like `DELETE /api/users/{id}`, check for a specific permission on the token (such as `users.delete`) instead of checking the role name directly.
- **Ownership checks** — a user can always view or edit their own profile. To view or edit someone else's, they need the right permission. This check happens in the code, not just through a role attribute.
- **Permissions kept separate from roles** — permissions (`users.read`, `users.write`, `users.delete`) are stored in the database and linked to roles through a join table. A role is just a named group of permissions. This means access rules can change without changing or redeploying any code.

## Why it's built this way

- **Login is built by hand instead of using ASP.NET Core Identity.** Identity would hide the exact parts (tokens, hashing, roles) this project is meant to show. Passwords are hashed with BCrypt; everything else is written from scratch on purpose.
- **Permissions are stored inside the token, not looked up from the database on every request.** This keeps every request fast and simple. The downside: if a user's permissions change, they won't see the change until they log in again or refresh their token. Since tokens only last 15 minutes, this delay is small and acceptable.
- **Refresh tokens are hashed before being saved.** Only the hash is stored in the database. The real token is given to the user once and never saved anywhere else — so even if the database leaks, the tokens in it are useless.
- **Tests use an in-memory database; the real app uses SQL Server.** `Program.cs` checks which kind of database it's connected to, and runs the right setup step for each one — real migrations for SQL Server, a simple "create" step for the in-memory one used in tests.

## Running locally

You need the .NET 10 SDK installed. The connection string in `appsettings.json` points to SQL Server LocalDB, which comes with Visual Studio and SQL Server tools on Windows. You don't need to set anything up — the app creates the database and tables automatically the first time it runs.

```bash
cd src/AuthRbac.Api
dotnet run
```

You can try the API at `/swagger`. Click the "Authorize" button and paste in just the access token — you don't need to add the word "Bearer" in front of it.

A demo admin account is seeded automatically:

| Email | Password |
|---|---|
| `priya@authrbac.local` | `Admin@12345` |

**Note:** the JWT secret key in `appsettings.json` is just a placeholder, not a real secret. If you use this outside of local testing, set a real secret key with `dotnet user-secrets set "Jwt:SecretKey" "<a long random value>"` or an environment variable. Never commit a real secret key.

## API

| Method | Route | Who can call it |
|---|---|---|
| POST | `/api/auth/register` | anyone |
| POST | `/api/auth/login` | anyone |
| POST | `/api/auth/refresh` | anyone (refresh token in body) |
| POST | `/api/auth/revoke` | anyone (refresh token in body) |
| GET | `/api/users/me` | any logged-in user |
| GET | `/api/users` | role `Admin` or `Manager` |
| GET | `/api/users/{id}` | yourself, or someone with the `users.read` permission |
| PUT | `/api/users/{id}` | yourself (name only), or someone with `users.write` (can also change role/active status) |
| DELETE | `/api/users/{id}` | someone with the `users.delete` permission |

## Tests

```bash
dotnet test
```

There are 17 tests. Some test small pieces, like password hashing and token creation. Others test the full API — checking that the right requests return 200, 401, or 403. The tests use an in-memory database, so you don't need SQL Server to run them.

## EF Core migrations

The `dotnet-ef` command-line tool is installed just for this project (see `dotnet-tools.json`), not installed globally on your machine:

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations add <Name> --project src/AuthRbac.Api --startup-project src/AuthRbac.Api --output-dir Data/Migrations
```

## Tools, packages & software

**Software & runtime**

| Item | Version | Why it's used |
|---|---|---|
| .NET SDK / ASP.NET Core | `net10.0` | Builds and runs the Web API |
| SQL Server LocalDB | Local dev | Stores users, roles, permissions, and hashed refresh tokens with no server setup |
| `dotnet-ef` (local tool) | `10.0.1` | Creates and applies database migrations for this repo only (see `dotnet-tools.json`) |

**Backend packages**

| Package | Version | Why it's used |
|---|---|---|
| `BCrypt.Net-Next` | `4.2.0` | Hashes and verifies passwords safely instead of storing plain text |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.1` | Reads and validates JWT access tokens on every protected request |
| `Microsoft.EntityFrameworkCore.SqlServer` | `10.0.1` | Connects Entity Framework Core to SQL Server |
| `Microsoft.EntityFrameworkCore.Design` | `10.0.1` | Lets `dotnet-ef` generate migrations from our C# models |
| `Swashbuckle.AspNetCore` | `11.0.1` | Serves the Swagger UI so you can test endpoints and pass JWT tokens in the browser |
| `System.Security.Cryptography.Pkcs` | `9.0.23` | Explicit version pin for cryptographic support needed by SQL Server/signing libraries |

**Testing packages**

| Package | Version | Why it's used |
|---|---|---|
| `xunit` | `2.9.3` | Runs unit and integration tests |
| `xunit.runner.visualstudio` | `3.1.4` | Lets `dotnet test` and Visual Studio discover and run xUnit tests |
| `Microsoft.NET.Test.Sdk` | `17.14.1` | Core test runner platform used by `dotnet test` |
| `Microsoft.AspNetCore.Mvc.Testing` | `10.0.1` | Boots the real API in memory so tests make real HTTP calls and check 200/401/403 |
| `Microsoft.EntityFrameworkCore.InMemory` | `10.0.1` | Replaces SQL Server during tests so `dotnet test` needs no real database |
| `coverlet.collector` | `6.0.4` | Collects code coverage data when running tests |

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

Docker, automatic testing on every push (CI/CD), and putting this online with a live link are still to do. These are planned for every project in the portfolio — see [ROADMAP.md](../../ROADMAP.md).
