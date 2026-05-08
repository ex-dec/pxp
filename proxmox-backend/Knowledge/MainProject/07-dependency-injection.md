# Dependency Injection

## Introduction

The boilerplate follows a convention-based approach to dependency injection registration. All services and repositories are registered via extension methods in the `Extensions/` directory. This document covers the registration patterns, required infrastructure services, and lifecycle scoping guidelines.

---

## Extension Method Files

```
Extensions/
├── ServiceExtensions.cs            # Application service registration
├── RepositoryExtensions.cs         # Repository registration
├── AuthenticationExtensions.cs     # JWT authentication setup
├── CorsExtensions.cs              # CORS policy setup
└── SwaggerExtensions.cs           # Swagger/OpenAPI setup
```

**Namespace:** `Sindika.AspNet.{AppCode}.Extensions`

---

## Service Registration — `ServiceExtensions.cs`

### Structure

```csharp
using Sindika.AspNet.{AppCode}.Application.Interfaces.Services;
using Sindika.AspNet.{AppCode}.Application.Services;

namespace Sindika.AspNet.{AppCode}.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddServices(this IServiceCollection services)
        {
            // Infrastructure services (from Sindika libraries)
            services.AddScoped(typeof(IUnitOfWork<>), typeof(UnitOfWork<>));
            services.AddScoped<ITransactionOption, TransactionOption>();
            services.AddScoped<ISynchronizeCache, SynchronizeCache>();

            // Application services
            services.AddScoped<IExampleService, ExampleService>();
            // Add new services here...

            return services;
        }
    }
}
```

### Required Infrastructure Services

These **must always** be registered in `AddServices`:

| Interface            | Implementation      | Purpose                              |
| -------------------- | ------------------- | ------------------------------------ |
| `IUnitOfWork<>`      | `UnitOfWork<>`      | Open-generic UoW for all contexts    |
| `ITransactionOption` | `TransactionOption` | Transaction rollback flag management |
| `ISynchronizeCache`  | `SynchronizeCache`  | Role-permission cache sync           |

### Adding a New Service

To register a new service, add a single line:

```csharp
services.AddScoped<IProductService, ProductService>();
```

---

## Repository Registration — `RepositoryExtensions.cs`

### Structure

```csharp
using Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories;
using Sindika.AspNet.{AppCode}.Infrastructure.Repositories;
using Sindika.AspNet.Authentication.Interfaces;
using Sindika.AspNet.Authentication.Repositories;
using Sindika.AspNet.Common.Interfaces;
using Sindika.AspNet.Common.Repositories;

namespace Sindika.AspNet.{AppCode}.Extensions
{
    public static class RepositoryExtensions
    {
        public static IServiceCollection AddRepositories(this IServiceCollection services)
        {
            // Core authentication repositories (from Sindika libraries)
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IProfileRepository, ProfileRepository>();
            services.AddScoped<IRoleProfileRepository, RoleProfileRepository>();
            services.AddScoped<IMenuRepository, MenuRepository>();
            services.AddScoped<IMenuPageEventRepository, MenuPageEventRepository>();
            services.AddScoped<IUserUserTypeRepository, UserUserTypeRepository>();
            services.AddScoped<IDeveloperUserTypeRepository, DeveloperUserTypeRepository>();
            services.AddScoped<IEmployeeUserTypeRepository, EmployeeUserTypeRepository>();
            services.AddScoped<IDeveloperRepository, DeveloperRepository>();
            services.AddScoped<IEmployeeRepository, EmployeeRepository>();

            // Application repositories
            services.AddScoped<IExampleRepository, ExampleRepository>();
            // Add new repositories here...

            return services;
        }
    }
}
```

### Required Core Repositories

These Sindika library repositories **must always** be registered for the auth system to function:

| Interface                  | Implementation            | Source Library                  |
| -------------------------- | ------------------------- | ------------------------------- |
| `IRoleRepository`          | `RoleRepository`          | `Sindika.AspNet.Authentication` |
| `IUserRepository`          | `UserRepository`          | `Sindika.AspNet.Common`         |
| `IProfileRepository`       | `ProfileRepository`       | `Sindika.AspNet.Authentication` |
| `IRoleProfileRepository`   | `RoleProfileRepository`   | `Sindika.AspNet.Authentication` |
| `IMenuRepository`          | `MenuRepository`          | `Sindika.AspNet.Authentication` |
| `IMenuPageEventRepository` | `MenuPageEventRepository` | `Sindika.AspNet.Authentication` |
| `IUserUserTypeRepository`  | `UserUserTypeRepository`  | `Sindika.AspNet.Common`         |

User type junction repositories are project-specific but follow the same pattern.

### Adding a New Repository

```csharp
services.AddScoped<IProductRepository, ProductRepository>();
```

---

## Authentication Extension — `AuthenticationExtensions.cs`

Configures JWT Bearer authentication with Keycloak:

```csharp
public static class AuthenticationExtensions
{
    public static IServiceCollection AddKeycloakJwtBearer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = false;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.ASCII.GetBytes(
                            configuration.GetValue<string>("JwtSettings:SecretKey") ?? "")),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ClockSkew = TimeSpan.Zero
                };
            });
        return services;
    }
}
```

---

## CORS Extension — `CorsExtensions.cs`

Configures a permissive CORS policy for development:

```csharp
public static class CorsExtensions
{
    public static IServiceCollection AddCustomCors(this IServiceCollection services)
    {
        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy
                    .AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader();
            });
        });
        return services;
    }
}
```

> **Note:** For production deployments, restrict origins, methods, and headers to specific allowed values.

---

## Swagger Extension — `SwaggerExtensions.cs`

Configures Swagger with Bearer token authentication and custom headers:

### Security Definitions

```csharp
// Bearer token authorization
c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
{
    Name = "Authorization",
    Type = SecuritySchemeType.ApiKey,
    Scheme = "bearer",
    BearerFormat = "JWT",
    In = ParameterLocation.Header,
    Description = "Enter 'Bearer' [space] and then your valid JWT token."
});

// Custom role header
c.AddSecurityDefinition("X-Role-Active", ...);  // Active role code
c.AddSecurityDefinition("X-Application-Active", ...);  // Active application ID
```

### Security Requirements

All three security definitions are added as global requirements so Swagger UI prompts for all of them.

---

## Registration in Program.cs

All extension methods are called in `Program.cs` during the builder phase:

```csharp
// Authentication
builder.Services.AddKeycloakJwtBearer(builder.Configuration);

// CORS
builder.Services.AddCustomCors();

// Swagger
builder.Services.AddCustomSwagger(builder.Configuration);

// Services & Repositories
builder.Services.AddServices();
builder.Services.AddRepositories();
```

---

## Lifecycle Scoping Guidelines

| Scope         | When to Use                                            | Example                         |
| ------------- | ------------------------------------------------------ | ------------------------------- |
| **Scoped**    | Services that need per-request state (DB context, UoW) | All services, repositories      |
| **Singleton** | Stateless services, configuration objects              | `IContentTypeProvider`          |
| **Transient** | Lightweight, stateless helpers                         | Rarely used in this boilerplate |

> **Default:** Use `AddScoped` for all application services and repositories. The `IUnitOfWork<>` creates a new DB context per request scope, so services must be scoped to share the same transaction context.

---

## Additional Registrations in Program.cs

Some services are registered directly in `Program.cs` rather than in extension classes:

```csharp
// JWT Service
builder.Services.AddJwtService(builder.Configuration);

// Seeder
builder.Services.AddHostedService<AppSeederService>();

// Content Type Provider (for file MIME type detection)
builder.Services.AddSingleton<IContentTypeProvider, FileExtensionContentTypeProvider>();

// Vault Secret Manager
builder.Services.AddVaultService(builder.Configuration);

// SignalR
builder.Services.AddSignalR()
    .AddMessagePackProtocol();

// External Connections
builder.Services.AddRedisService(builder.Configuration);
builder.Services.AddPostgreSqlService(builder.Configuration);
// builder.Services.AddRabbitMQClient(builder.Configuration);  // Optional

// Sindika Authentication & Authorization
builder.Services.AddDbAuthorization<Context>();
builder.Services.AddSSOAuthentication(builder.Configuration);

// Enrichment & Validation
builder.Services.Configure<EnrichmentSettings>(...);
builder.Services.Configure<ValidationSettings>(...);

// Storage
builder.Services.AddStorageService(builder.Configuration);
```
