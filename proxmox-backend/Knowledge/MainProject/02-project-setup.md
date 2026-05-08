# Project Setup

## Introduction

This document covers how to set up a new project using the Sindika ASP.NET Core backend boilerplate. It explains the namespace conventions, NuGet dependencies, `Program.cs` bootstrap flow, and the renaming process required when creating a new project from the boilerplate.

---

## Creating a New Project from the Boilerplate

### Step 1: Clone the Boilerplate

Clone or copy the boilerplate repository to start a new project.

### Step 2: Rename the Application Code

The boilerplate uses `App000` as a placeholder application code. Every new project must replace this with a unique application code (e.g., `App001`, `App002`, or a descriptive code like `HrModule`).

> **Application Code Convention**: The application code is used throughout the project in namespaces, table prefixes, and configuration. Choose a consistent code (typically `AppXXX` format) and apply it project-wide.

#### Files and References to Update

1. **Root Namespace** — Rename all occurrences of `Sindika.AspNet.App000` to `Sindika.AspNet.{YourAppCode}`:
   - All `.cs` files across all layers
   - The `.csproj` file (project name)
   - The `.sln` file (solution name)

2. **Project File** — Rename `nedo-studio-backend.csproj` to `{your-project-name}.csproj`

3. **Solution File** — Rename `nedo-studio-backend.sln` to `{your-project-name}.sln`

4. **Dockerfile** — Update the `.csproj` reference and `.dll` entry point name

5. **Launch Settings** — Update `Properties/launchSettings.json` if needed (ports, URLs)

6. **Table Prefix** — In entity `[Table]` attributes, replace `dbs000` with `dbs{appcode}` (e.g., `dbs001`)

### Step 3: Configure Settings

1. Copy `appsettings.json` and create `appsettings.Development.json` with actual development values (this file is gitignored).

2. Update connection strings, Keycloak settings, storage configuration, and JWT secrets for your environment.

### Step 4: Set Up Database

```bash
# Create initial migration
dotnet ef migrations add InitialCreate

# Apply migration to database
dotnet ef database update
```

### Step 5: Run the Application

```bash
dotnet run
```

The application will start at the URL configured in `Properties/launchSettings.json` (default: `http://localhost:5009`).

---

## Namespace Convention

All code in the project follows this namespace pattern:

```
Sindika.AspNet.{AppCode}.{Layer}.{Feature}
```

### Examples

| Namespace                                                   | Description                 |
| ----------------------------------------------------------- | --------------------------- |
| `Sindika.AspNet.App000.Domain.Entities`                     | Domain entity classes       |
| `Sindika.AspNet.App000.Infrastructure.DataContext`          | EF Core DbContext           |
| `Sindika.AspNet.App000.Infrastructure.Repositories`         | Repository implementations  |
| `Sindika.AspNet.App000.Application.Interfaces.Services`     | Service interfaces          |
| `Sindika.AspNet.App000.Application.Interfaces.Repositories` | Repository interfaces       |
| `Sindika.AspNet.App000.Application.Services`                | Service implementations     |
| `Sindika.AspNet.App000.Application.DTOs.{Feature}`          | DTOs grouped by feature     |
| `Sindika.AspNet.App000.Application.Seeders`                 | Database seeders            |
| `Sindika.AspNet.App000.API.Controllers`                     | API controllers             |
| `Sindika.AspNet.App000.API.Middlewares`                     | Custom middlewares          |
| `Sindika.AspNet.App000.API.Models.{Feature}`                | API request models          |
| `Sindika.AspNet.App000.Extensions`                          | DI extension methods        |
| `Sindika.AspNet.App000.Common.Helpers`                      | Shared helper utilities     |
| `Sindika.AspNet.App000.Configuration`                       | Configuration setup classes |

---

## NuGet Package References

The `.csproj` file defines all required dependencies:

### Sindika Internal Packages

```xml
<PackageReference Include="Sindika.AspNet.Authentication" Version="1.12.10" />
<PackageReference Include="Sindika.AspNet.Common" Version="1.8.2" />
<PackageReference Include="Sindika.AspNet.Connection" Version="1.6.2" />
<PackageReference Include="Sindika.AspNet.Enrichment" Version="1.1.0" />
<PackageReference Include="Sindika.AspNet.Exception" Version="1.0.0" />
<PackageReference Include="Sindika.AspNet.QueryBuilder" Version="1.4.0" />
<PackageReference Include="Sindika.AspNet.RequestResponse" Version="1.3.0" />
<PackageReference Include="Sindika.AspNet.Storage" Version="1.2.1" />
<PackageReference Include="Sindika.AspNet.Validation" Version="1.2.3" />
```

### Third-Party Packages

```xml
<PackageReference Include="Mapster" Version="7.4.0" />
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.1" />
<PackageReference Include="Microsoft.AspNetCore.OpenApi" Version="9.0.0" />
<PackageReference Include="Microsoft.AspNetCore.SignalR" Version="1.2.0" />
<PackageReference Include="Microsoft.AspNetCore.SignalR.Protocols.MessagePack" Version="9.0.1" />
<PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="9.0.0" />
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="9.0.0" />
<PackageReference Include="Serilog.AspNetCore" Version="8.0.2" />
<PackageReference Include="SSH.NET" Version="2025.0.0" />
<PackageReference Include="Swashbuckle.AspNetCore" Version="7.2.0" />
<PackageReference Include="System.IdentityModel.Tokens.Jwt" Version="8.15.0" />
<PackageReference Include="Antlr4.Runtime.Standard" Version="4.13.1" />
```

> **Note:** Sindika packages are hosted on an internal NuGet feed. Ensure the `NuGet.Config` file points to the correct feed URL.

---

## Program.cs Bootstrap Flow

The `Program.cs` file is the application entry point and follows a specific initialization order. Understanding this flow is critical for extending the boilerplate.

### Builder Phase (Service Registration)

```
1. Configure Serilog Logging
2. Configure Mapster Object Mapping
3. Load Configuration (appsettings + environment variables)
4. Add Controllers (with ValidateModelStateFilter)
5. Configure Keycloak JWT Bearer Authentication
6. Add HTTP Client, API Explorer, HttpContextAccessor
7. Add CORS Policy
8. Add Swagger Documentation
9. Register Application Services (AddServices())
10. Register Repositories (AddRepositories())
11. Add Authorization
12. Add Storage Services
13. Add External Connections (Redis, PostgreSQL, RabbitMQ)
14. Add DB Authorization & SSO Authentication (Sindika)
15. Configure Enrichment Settings
16. Configure Validation Settings
17. Suppress Default Model State Invalid Filter
18. Configure DbContextFactory with PostgreSQL
19. Register JWT Service, Seeder, Content Type Provider, Vault, SignalR
```

### Application Phase (Middleware Pipeline)

```
1. Use CORS
2. EnabledBufferingMiddleware        — Enable request body re-reading
3. GlobalExceptionMiddleware          — Catch and format all exceptions
4. AuthenticationMiddleware           — Sindika token validation
5. AuthorizationMiddleware            — Sindika RBAC enforcement
6. TransactionOptionMiddleware        — Parse rollback options from request
7. InputValidationMiddleware          — Sindika input validation
```

### Startup Phase (Runtime Initialization)

```
1. Fetch Secrets (PostgreSQL, Redis, RabbitMQ, SSO, Storage)
2. Run Health Checks (Redis, PostgreSQL, RabbitMQ, Storage, JWT, SSO)
3. Configure Swagger UI
4. Configure HTTP Settings (forwarded headers, HTTPS redirect)
5. Use Authentication & Authorization
6. Map Controllers
7. Log Application Ready State
8. Run Application
```

> **Important:** The middleware order matters significantly. `EnabledBufferingMiddleware` must come first to allow subsequent middleware to re-read the request body. `GlobalExceptionMiddleware` must be early to catch all downstream exceptions.

---

## Project Settings

### Target Framework

```xml
<PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
</PropertyGroup>
```

- **Nullable Reference Types**: Enabled project-wide. All reference types are non-nullable by default; use `?` suffix for nullable types.
- **Implicit Usings**: Enabled for common `System.*` and `Microsoft.*` namespaces.

### Local Development Profile

```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:5009",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

### Docker Exposed Port

The Dockerfile exposes port `5144`:

```dockerfile
EXPOSE 5144
ENV ASPNETCORE_URLS=http://+:5144
```

Update this port as needed per project deployment requirements.
