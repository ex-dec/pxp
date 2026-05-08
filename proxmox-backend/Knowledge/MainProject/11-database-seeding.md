# Database Seeding

## Introduction

The boilerplate uses an `IHostedService` implementation called `AppSeederService` to seed initial data into the database on application startup. Seeding is idempotent — it only inserts records that don't already exist. The seeder handles both core authentication entities (UserTypes, Roles, Profiles, etc.) and project-specific entities.

---

## Architecture

```
Application/
└── Seeders/
    ├── AppSeederService.cs    # Main orchestrator (IHostedService)
    └── ExampleSeeder.cs       # Entity-specific seed data
```

**Namespace:** `Sindika.AspNet.{AppCode}.Application.Seeders`

---

## AppSeederService

The `AppSeederService` implements `IHostedService` and runs once at application startup:

```csharp
public class AppSeederService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AppSeederService> _logger;

    public AppSeederService(
        IServiceProvider serviceProvider,
        ILogger<AppSeederService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        // ... seeding logic ...
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
```

### Registration in `Program.cs`

```csharp
builder.Services.AddHostedService<AppSeederService>();
```

---

## Seed Execution Order

The seeder follows a strict order to respect entity dependencies:

```
1. UserTypes         — Define user categories (Developer, Employee)
2. Roles             — Define roles linked to UserTypes
3. Profiles          — Define permission profiles matching roles
4. RoleProfiles      — Link Roles to Profiles
5. Menus             — Define navigation menu structure
6. MenuPageEvents    — Link Menus to Pages and Events
7. Custom Entities   — Project-specific seed data (Example, etc.)
8. Cache Sync        — Regenerate Redis cache for all roles
```

> **Important:** The order matters because later seeds reference entities created in earlier seeds (e.g., Roles reference UserTypes, RoleProfiles reference both Roles and Profiles).

---

## Seeder Pattern

### Entity-Specific Seeder Class

Each entity that needs seed data has a dedicated seeder class with a static `GetData()` method:

```csharp
using Sindika.AspNet.{AppCode}.Domain.Entities;

namespace Sindika.AspNet.{AppCode}.Application.Seeders;

public class {Entity}Seeder
{
    public {Entity}Seeder() { }

    public static List<{Entity}> GetData()
    {
        return
        [
            new {Entity}
            {
                Id = {Entity}.{ConstantGuid},    // Predefined GUID
                Name = "Entity Name",
                Code = {Entity}.{ConstantCode},  // Predefined code constant
                Description = "Description.",
                Order = 1,
                IsActive = true,
            },
            // ... more seed data ...
        ];
    }
}
```

### Concrete Example: `ExampleSeeder`

```csharp
public class ExampleSeeder
{
    public ExampleSeeder() { }

    public static List<Example> GetData()
    {
        return
        [
            new Example
            {
                Id = Example.ExampleDataGuid,
                Name = "Example Data",
                Code = Example.ExampleData,
                Description = "Example description.",
                Order = 1,
                IsActive = true,
            },
        ];
    }
}
```

---

## Idempotent Seed Logic

The `AppSeederService` uses check-before-insert logic from the repositories to ensure seed data is only inserted once:

### Pattern 1: Batch Insert with Existence Check

```csharp
private async Task SeedEntities<T>(
    IBaseRepository<T> repository,
    List<T> seedData) where T : class, IBaseEntity
{
    foreach (var entity in seedData)
    {
        var existing = await repository.GetAsync(entity.Id);
        if (existing == null)
        {
            await repository.CreateAsync(entity);
        }
    }
}
```

### Pattern 2: Using `AddEntitiesInBatch`

The seeder can also use batch helper methods for bulk insertion:

```csharp
await AddEntitiesInBatch(repository, seedData, batchSize: 100);
```

---

## Seeding Core Authentication Entities

### UserTypes

User types define the categories of users in the system:

```csharp
var userTypes = new List<UserType>
{
    new UserType
    {
        Id = Guid.Parse("..."),
        Name = "Developer",
        Code = nameof(DeveloperUserType),
        IsActive = true,
    },
    new UserType
    {
        Id = Guid.Parse("..."),
        Name = "Employee",
        Code = nameof(EmployeeUserType),
        IsActive = true,
    },
};
```

> **Key Convention:** The `Code` for a UserType uses `nameof(JunctionEntityType)` (e.g., `nameof(DeveloperUserType)`). This code is used during user synchronization to determine which junction entity to create.

### Roles

Roles are linked to UserTypes and match Keycloak role codes:

```csharp
var roles = new List<Role>
{
    new Role
    {
        Id = Guid.Parse("..."),
        Name = "Developer",
        Code = "developer",     // Must match Keycloak role code
        UserTypeId = developerUserTypeId,
        IsActive = true,
    },
};
```

### Profiles

Profiles define permission sets that are assigned to roles:

```csharp
var profiles = new List<Profile>
{
    new Profile
    {
        Id = Guid.Parse("..."),
        Name = "Developer",
        Code = "developer",     // Should match role code for auto-sync
        IsActive = true,
    },
};
```

### RoleProfiles

Links roles to their permission profiles:

```csharp
var roleProfiles = new List<RoleProfile>
{
    new RoleProfile
    {
        Id = Guid.Parse("..."),
        RoleId = roleId,
        ProfileId = profileId,
    },
};
```

### Menus

Navigation menu items for the frontend:

```csharp
var menus = new List<Menu>
{
    new Menu
    {
        Id = Guid.Parse("..."),
        Name = "Example",
        Code = "example",
        Icon = "pi pi-box",
        Path = "/example",
        Order = 1,
        IsActive = true,
    },
};
```

### MenuPageEvents

Links menus to their page/event combinations and assigns them to profiles:

```csharp
// This seeds Page, Event, PageEvent, MenuPageEvent, and ProfilePageEvent records
```

---

## Cache Synchronization

After seeding all data, the seeder regenerates the Redis cache for role-based access control:

```csharp
// Clear existing cache
await _synchronizeCache.ClearKeys(roleCodes);

// Regenerate cache from database
await _synchronizeCache.GenerateRoleKeys(roleCodes);
```

This ensures the `AuthorizationMiddleware` has up-to-date permission data in Redis immediately after seeding.

---

## Adding Seed Data for a New Entity

### Step 1: Add Constants to the Entity

```csharp
public class Product : IBaseEntity
{
    // ... properties ...

    // Seed data constants
    public const string DefaultProduct = "default_product";
    public static Guid DefaultProductGuid = Guid.Parse("...");
}
```

### Step 2: Create a Seeder Class

```csharp
// Application/Seeders/ProductSeeder.cs
public class ProductSeeder
{
    public static List<Product> GetData()
    {
        return
        [
            new Product
            {
                Id = Product.DefaultProductGuid,
                Name = "Default Product",
                Code = Product.DefaultProduct,
                Order = 1,
                IsActive = true,
            },
        ];
    }
}
```

### Step 3: Call the Seeder in `AppSeederService`

Add the seed call at the end of the `StartAsync` method (after core auth entities):

```csharp
// In AppSeederService.StartAsync()
var productRepository = scope.ServiceProvider.GetRequiredService<IProductRepository>();
await SeedEntities(productRepository, ProductSeeder.GetData());
```

### Step 4: Add Menu and Permissions

If the entity has its own page in the frontend, add menu entries and page/event access grants in the seeder.
