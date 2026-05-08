# Architecture Overview

## Introduction

This document provides a comprehensive overview of the Sindika ASP.NET Core backend boilerplate. The boilerplate is designed as a standardized foundation for all backend projects, implementing **Clean Architecture** principles with a layered separation of concerns. It leverages a suite of Sindika internal NuGet libraries that provide authentication, authorization, validation, exception handling, database query building, request/response standardization, enrichment, and external connection management.

---

## Architecture Pattern

The boilerplate follows **Clean Architecture** (also known as Onion Architecture), where dependencies flow inward—outer layers depend on inner layers, never the reverse.

```
┌──────────────────────────────────────────────────┐
│                   API Layer                      │
│  Controllers, Middlewares, Request Models         │
├──────────────────────────────────────────────────┤
│              Application Layer                   │
│  Services, Interfaces, DTOs, Seeders             │
├──────────────────────────────────────────────────┤
│               Domain Layer                       │
│  Entities (business models)                      │
├──────────────────────────────────────────────────┤
│            Infrastructure Layer                  │
│  DataContext (EF Core), Repositories             │
├──────────────────────────────────────────────────┤
│        Cross-Cutting Concerns                    │
│  Extensions, Common, Configuration               │
└──────────────────────────────────────────────────┘
```

---

## Project Structure

```
Root/
├── Program.cs                        # Application entry point and bootstrap
├── {ProjectName}.csproj              # NuGet references and project settings
├── appsettings.json                  # Production configuration template
├── appsettings.Development.json      # Development configuration (gitignored)
├── Dockerfile                        # Multi-stage Docker build
├── .gitlab-ci.yml                    # CI/CD pipeline definition
│
├── API/                              # Presentation Layer
│   ├── Controllers/                  # API controllers
│   │   ├── BaseController.cs         # Abstract base with auth helpers
│   │   ├── BaseUserTypeRoleController.cs  # Generic user-type role controller
│   │   ├── AuthController.cs         # SSO authentication endpoints
│   │   ├── ExampleController.cs      # CRUD example reference
│   │   └── {Feature}Controller.cs    # Feature-specific controllers
│   ├── Middlewares/                   # Custom middleware
│   │   ├── EnabledBufferingMiddleware.cs
│   │   ├── GlobalExceptionMiddleware.cs
│   │   └── TransactionOptionMiddleware.cs
│   └── Models/                       # API request models (with validation)
│       ├── Example/
│       │   └── ExampleRequest.cs
│       └── {Feature}/
│           └── {Action}Request.cs
│
├── Application/                      # Business Logic Layer
│   ├── DTOs/                         # Data Transfer Objects
│   │   ├── Example/
│   │   │   ├── ExampleDTO.cs         # Detail response DTO
│   │   │   ├── ExamplePaginationDTO.cs  # Pagination item DTO
│   │   │   └── ExampleParam.cs       # Create/update parameter DTO
│   │   └── {Feature}/
│   ├── Interfaces/                   # Abstraction contracts
│   │   ├── Repositories/
│   │   │   └── IExampleRepository.cs
│   │   └── Services/
│   │       └── IExampleService.cs
│   ├── Services/                     # Service implementations
│   │   ├── ExampleService.cs
│   │   ├── AuthService.cs
│   │   └── {Feature}Service.cs
│   └── Seeders/                      # Database seeding
│       ├── AppSeederService.cs       # Main seeder orchestrator
│       └── ExampleSeeder.cs          # Entity-specific seed data
│
├── Domain/                           # Core Business Entities
│   └── Entities/
│       ├── Example.cs                # Standard entity reference
│       ├── Developer.cs              # User type entity
│       ├── DeveloperUserType.cs      # User-UserType junction
│       ├── Employee.cs               # User type entity
│       └── EmployeeUserType.cs       # User-UserType junction
│
├── Infrastructure/                   # Data Access Layer
│   ├── DataContext/
│   │   └── Context.cs                # EF Core DbContext (extends AuthContext)
│   └── Repositories/
│       ├── ExampleRepository.cs      # Standard repository reference
│       └── {Feature}Repository.cs
│
├── Extensions/                       # DI Registration Extensions
│   ├── ServiceExtensions.cs          # Service registration
│   ├── RepositoryExtensions.cs       # Repository registration
│   ├── AuthenticationExtensions.cs   # JWT auth configuration
│   ├── CorsExtensions.cs            # CORS policy configuration
│   └── SwaggerExtensions.cs         # Swagger/OpenAPI configuration
│
├── Common/                           # Shared Utilities
│   └── Helpers/
│       ├── ConstantHelper.cs         # Application-wide constants
│       └── HealthCheckHelper.cs      # Startup health check utility
│
├── Configuration/                    # Configuration Setup
│   ├── LoggingConfiguration.cs       # Serilog configuration
│   └── MapsterConfiguration.cs       # Object mapping configuration
│
├── Migrations/                       # EF Core Migrations
├── Properties/
│   └── launchSettings.json           # Local development launch profiles
│
└── Knowledge/                        # Documentation & Knowledge Base
    ├── MainProject/                  # Main project documentation (this)
    └── Sindika.AspNet.*/             # Internal library documentation
```

---

## Technology Stack

| Category           | Technology                  | Version  | Purpose                         |
| ------------------ | --------------------------- | -------- | ------------------------------- |
| **Runtime**        | .NET                        | 9.0      | Application runtime             |
| **Framework**      | ASP.NET Core                | 9.0      | Web API framework               |
| **ORM**            | Entity Framework Core       | 9.0      | Database access and migrations  |
| **Database**       | PostgreSQL (Npgsql)         | 9.0      | Primary relational database     |
| **Caching**        | Redis (StackExchange.Redis) | —        | Distributed caching             |
| **Messaging**      | RabbitMQ                    | —        | Message queue (optional)        |
| **Object Storage** | MinIO / S3-compatible       | —        | File storage                    |
| **Object Mapping** | Mapster                     | 7.4.0    | DTO ↔ Entity mapping            |
| **Logging**        | Serilog                     | 8.0.2    | Structured logging              |
| **Authentication** | Keycloak (OpenID Connect)   | —        | SSO identity provider           |
| **JWT**            | System.IdentityModel.Tokens | 8.15.0   | Token generation and validation |
| **Real-time**      | SignalR + MessagePack       | 9.0.1    | WebSocket communication         |
| **API Docs**       | Swashbuckle (Swagger)       | 7.2.0    | OpenAPI documentation           |
| **SSH**            | SSH.NET                     | 2025.0.0 | SSH protocol support            |
| **Parsing**        | ANTLR4                      | 4.13.1   | Grammar parsing (query builder) |

---

## Sindika Internal NuGet Libraries

These are proprietary libraries developed by Sindika, distributed via an internal NuGet feed. Each library handles a specific cross-cutting concern:

| Library                          | Version | Purpose                                                                                                                                                                                             |
| -------------------------------- | ------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Sindika.AspNet.Common`          | 1.8.2   | Base interfaces (`IBaseEntity`, `IBaseCrudService`, `IBaseRepository`), base services (`BaseCrudService`, `BaseAppService`), UnitOfWork, cache service, common entities (User, Role, Profile, etc.) |
| `Sindika.AspNet.Authentication`  | 1.12.10 | Keycloak SSO integration, JWT service, authentication/authorization middleware, `[Page]`/`[Event]`/`[PublicScope]`/`[PrivateScope]` attributes, `AuthContext` DbContext                             |
| `Sindika.AspNet.Connection`      | 1.6.2   | Connection managers for PostgreSQL, Redis, and RabbitMQ with secret management and health checks                                                                                                    |
| `Sindika.AspNet.Enrichment`      | 1.1.0   | Request enrichment middleware (RequestId, CorrelationId, ClientIp, UserInformation, etc.)                                                                                                           |
| `Sindika.AspNet.Exception`       | 1.0.0   | Typed exception hierarchy (BadRequest, NotFound, Unauthorized, Forbidden, InternalServerError) with error codes                                                                                     |
| `Sindika.AspNet.QueryBuilder`    | 1.4.0   | `BaseRepository` with dynamic query building, filtering, sorting, and pagination                                                                                                                    |
| `Sindika.AspNet.RequestResponse` | 1.3.0   | Standardized `BaseRequest<T>`, `BaseResponse<T,TInfo>`, `PaginationQuery`, `PaginationResponse<T>`, `ResponseHelper`                                                                                |
| `Sindika.AspNet.Validation`      | 1.2.3   | Validation attributes (`[Mandatory]`, `[MaxLength]`, `[SnakeCase]`, `[PositiveNumber]`, etc.), `ValidateModelStateFilter`, `InputValidationMiddleware`                                              |
| `Sindika.AspNet.Storage`         | 1.2.1   | Abstraction layer for object storage (MinIO, DigitalOcean Spaces, Wasabi, GCP, Azure)                                                                                                               |
| `Sindika.AspNet.SecretManager`   | —       | HashiCorp Vault integration for runtime secret retrieval                                                                                                                                            |

> **Note:** Detailed documentation for each Sindika library is available in the `Knowledge/Sindika.AspNet.*` directories.

---

## Key Design Principles

1. **Convention over Configuration**: File placement, naming patterns, and inheritance hierarchies are standardized so that all projects follow identical patterns.

2. **Dependency Injection**: All services and repositories are registered via extension methods in the `Extensions/` directory, using `IServiceCollection` extension patterns.

3. **Soft Delete**: Entities are never physically deleted. The `IsActive` flag and `DeletedDate`/`DeletedBy` fields track deletion state.

4. **Audit Trail**: Every entity includes `CreatedDate`, `CreatedBy`, `UpdatedDate`, `UpdatedBy`, `DeletedDate`, and `DeletedBy` fields.

5. **Transactional Consistency**: The `IUnitOfWork<Context>` pattern ensures database operations are wrapped in transactions with commit/rollback support.

6. **Role-Based Access Control (RBAC)**: The `[Page]` and `[Event]` attributes on controllers define which pages and events a role must have access to. The `AuthorizationMiddleware` enforces these permissions via Redis-cached role profiles.

7. **Standardized API Contracts**: All requests use `BaseRequest<T>` and all responses use `BaseResponse<TData, TInfo>` via `ResponseHelper`, ensuring consistent API structure across all endpoints.

8. **Generic CRUD Pattern**: The `BaseCrudService<...>` and `BaseRepository<TEntity, TContext>` provide complete CRUD + pagination operations out of the box with zero boilerplate code for standard entities.
