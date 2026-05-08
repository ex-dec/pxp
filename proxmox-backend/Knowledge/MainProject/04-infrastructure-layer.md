# Infrastructure Layer

## Introduction

The Infrastructure layer handles all data access concerns. It contains the Entity Framework Core `DbContext` and repository implementations. The boilerplate uses the **Repository Pattern** with a **Unit of Work** abstraction provided by `Sindika.AspNet.Common`.

---

## Directory Structure

```
Infrastructure/
├── DataContext/
│   └── Context.cs            # EF Core DbContext (extends AuthContext)
└── Repositories/
    ├── ExampleRepository.cs   # Standard CRUD repository
    ├── DeveloperRepository.cs
    └── {Feature}Repository.cs
```

**Namespace:**

- `Sindika.AspNet.{AppCode}.Infrastructure.DataContext`
- `Sindika.AspNet.{AppCode}.Infrastructure.Repositories`

---

## DbContext — `Context.cs`

The project's `DbContext` inherits from `AuthContext` (from `Sindika.AspNet.Authentication.Data`), which itself extends `DbContext`. The `AuthContext` provides built-in `DbSet` registrations for core authentication entities (Users, Roles, Profiles, Pages, Events, etc.).

### Structure

```csharp
using Microsoft.EntityFrameworkCore;
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.Authentication.Data;

namespace Sindika.AspNet.{AppCode}.Infrastructure.DataContext
{
    public class Context : AuthContext
    {
        public Context(DbContextOptions<AuthContext> options)
            : base(options) { }

        // Register project-specific DbSets
        public DbSet<Example> Examples => Set<Example>();
        // Add new DbSets here for each entity

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure indexes for custom entities
            modelBuilder.Entity<Example>()
                .HasIndex(c => new { c.IsActive, c.Code });

            // Add additional entity configurations here
        }
    }
}
```

### Key Points

1. **Always call `base.OnModelCreating(modelBuilder)`** — This ensures that the `AuthContext` entity configurations are applied (Users, Roles, Profiles, etc.).

2. **Constructor parameter** — The constructor takes `DbContextOptions<AuthContext>` (not `DbContextOptions<Context>`). This is because `AuthContext` defines the generic parameter.

3. **Expression-bodied DbSet** — Use `=> Set<TEntity>()` syntax for DbSet declarations.

4. **Index configuration** — Always create composite indexes on `{ IsActive, Code }` for entities that are queried by code with soft-delete filtering.

### Registering New Entities

When adding a new entity to the project:

1. Add a `DbSet` property in `Context.cs`
2. Configure any indexes or relationships in `OnModelCreating`
3. Create and apply a migration

```csharp
// Step 1: Add DbSet
public DbSet<Product> Products => Set<Product>();

// Step 2: Configure in OnModelCreating
modelBuilder.Entity<Product>()
    .HasIndex(c => new { c.IsActive, c.Code });
```

### User Type Entity Registration

User type junction entities share the same table (`USER_USERTYPE_TABLENAME`). They must be explicitly mapped:

```csharp
// Map to shared table
modelBuilder.Entity<DeveloperUserType>().ToTable(USER_USERTYPE_TABLENAME);
// Add index for the foreign key
modelBuilder.Entity<DeveloperUserType>().HasIndex(c => new { c.DeveloperId });
// Add index on the main entity
modelBuilder.Entity<Developer>().HasIndex(c => new { c.IsActive, c.Code });
```

> **Note:** `USER_USERTYPE_TABLENAME` is a constant defined in `AuthContext` that provides the shared table name for all `UserUserType` junction entities.

---

## DbContext Registration in Program.cs

The `Context` is registered using `AddDbContextFactory` to support scoped contexts:

```csharp
builder.Services.AddDbContextFactory<Context>(
    (serviceProvider, options) =>
    {
        var connectionService = serviceProvider
            .GetRequiredService<PostgresqlConnectionManager>();
        var connectionString = connectionService.GetConnectionString();
        options.UseNpgsql(connectionString);
    }
);
```

> **Important:** The connection string is obtained from `PostgresqlConnectionManager` (from `Sindika.AspNet.Connection`), not from `IConfiguration` directly. This allows for runtime secret resolution from Vault or other secret managers.

---

## Repository Pattern

### Repository Interface

Repository interfaces are defined in the Application layer and extend `IBaseRepository<TEntity>` from `Sindika.AspNet.Common.Interfaces`:

```csharp
// Application/Interfaces/Repositories/IExampleRepository.cs
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.Common.Interfaces;

namespace Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories
{
    public interface IExampleRepository : IBaseRepository<Example> { }
}
```

The `IBaseRepository<TEntity>` provides the following operations:

- `CreateAsync(TEntity entity)` — Insert a new entity
- `CreateRangeAsync(List<TEntity> entities)` — Bulk insert
- `UpdateAsync(TEntity entity)` — Update an existing entity
- `UpdateRangeAsync(List<TEntity> entities)` — Bulk update
- `DeleteAsync(TEntity entity)` — Soft delete (sets `IsActive = false`)
- `GetAsync(Guid id)` — Get by primary key
- `GetsAsync(Func<IQueryable<TEntity>, IQueryable<TEntity>> query)` — Custom query
- `GetByCodeAsync(string code)` — Get by code field
- `GetsByCodeAsync(List<string> codes)` — Get multiple by codes
- `GetByIdentifiersAsync(Dictionary<string, object> identifiers)` — Get by multiple field identifiers

### Repository Implementation

Repository implementations are in the Infrastructure layer and extend `BaseRepository<TEntity, TContext>` from `Sindika.AspNet.QueryBuilder.Repositories`:

```csharp
// Infrastructure/Repositories/ExampleRepository.cs
using Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories;
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.{AppCode}.Infrastructure.DataContext;
using Sindika.AspNet.Common.Interfaces;
using Sindika.AspNet.QueryBuilder.Repositories;

namespace Sindika.AspNet.{AppCode}.Infrastructure.Repositories
{
    public class ExampleRepository : BaseRepository<Example, Context>, IExampleRepository
    {
        public ExampleRepository(IUnitOfWork<Context> unitOfWork)
            : base(unitOfWork) { }
    }
}
```

### Key Points

1. **Minimal boilerplate** — Standard repositories require only class declaration, inheritance, and constructor. All CRUD and query operations are provided by `BaseRepository`.

2. **`IUnitOfWork<Context>` dependency** — Repositories receive the UnitOfWork via constructor injection, which provides access to the DbContext and transaction management.

3. **Custom repository methods** — Add custom methods to the interface and implement them in the repository class when the standard `IBaseRepository` methods are insufficient.

---

## Adding Custom Repository Methods

When standard CRUD operations are not enough, add custom methods:

```csharp
// Interface
public interface IProductRepository : IBaseRepository<Product>
{
    Task<List<Product>> GetActiveProductsByCategoryAsync(string categoryCode);
}

// Implementation
public class ProductRepository : BaseRepository<Product, Context>, IProductRepository
{
    public ProductRepository(IUnitOfWork<Context> unitOfWork)
        : base(unitOfWork) { }

    public async Task<List<Product>> GetActiveProductsByCategoryAsync(string categoryCode)
    {
        return await GetsAsync(query =>
            query.Where(p => p.IsActive && p.CategoryCode == categoryCode)
                 .OrderBy(p => p.Order)
        );
    }
}
```

---

## Unit of Work — `IUnitOfWork<TContext>`

The `IUnitOfWork<TContext>` interface (from `Sindika.AspNet.Common.Interfaces`) manages database transactions:

| Method                    | Description                             |
| ------------------------- | --------------------------------------- |
| `BeginTransactionAsync()` | Begin a new database transaction        |
| `CommitAsync()`           | Commit the current transaction          |
| `RollbackAsync()`         | Rollback the current transaction        |
| `GetContext()`            | Get the underlying `DbContext` instance |

### Transaction Pattern

Services use the Unit of Work for explicit transaction management:

```csharp
await _unitOfWork.BeginTransactionAsync();
try
{
    // Perform database operations
    await _repository.CreateAsync(entity);
    await _unitOfWork.CommitAsync();
}
catch (Exception)
{
    await _unitOfWork.RollbackAsync();
    throw;
}
```

The `TransactionOption` scoped service controls rollback behavior based on the `BaseRequest.Options.RollbackOnFailure` flag.

---

## EF Core Migrations

### Creating a Migration

```bash
dotnet ef migrations add {MigrationName}
```

### Applying Migrations

```bash
dotnet ef database update
```

### Removing the Last Migration

```bash
dotnet ef migrations remove
```

> **Best Practice:** Name migrations descriptively, e.g., `AddProductEntity`, `AddCategoryCodeToProduct`, `CreateOrderIndexes`.

---

## AuthContext Built-in DbSets

The `AuthContext` (from `Sindika.AspNet.Authentication`) provides these pre-configured `DbSet` properties:

| DbSet               | Entity             | Description                     |
| ------------------- | ------------------ | ------------------------------- |
| `Users`             | `User`             | Application users               |
| `Roles`             | `Role`             | User roles                      |
| `UserTypes`         | `UserType`         | User type definitions           |
| `UserUserTypes`     | `UserUserType`     | User-role-usertype junction     |
| `Profiles`          | `Profile`          | Permission profiles             |
| `RoleProfiles`      | `RoleProfile`      | Role-profile assignment         |
| `Pages`             | `Page`             | Page definitions for RBAC       |
| `Events`            | `Event`            | Event definitions for RBAC      |
| `PageEvents`        | `PageEvent`        | Page-event junction             |
| `ProfilePageEvents` | `ProfilePageEvent` | Profile-page-event access grant |
| `Menus`             | `Menu`             | Navigation menu structure       |
| `MenuPageEvents`    | `MenuPageEvent`    | Menu-page-event junction        |

These entities are automatically available in the project's `Context` class through inheritance.
