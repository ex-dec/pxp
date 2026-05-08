# User Type System

## Introduction

The boilerplate implements a polymorphic user type system that allows different categories of users (e.g., Developer, Employee) to coexist within the same application. Each user type has its own profile data entity and a junction entity that links users to their type-specific data and roles. This system is central to the authentication flow and role-based access control.

---

## Core Concepts

```
┌───────────────────────────────────────────────┐
│                    User                        │
│  (from Sindika.AspNet.Common.Entities)         │
│  - Id, Name, Email, Username, IsSuper         │
└────────────────────┬──────────────────────────┘
                     │ 1:N
          ┌──────────┴──────────┐
          │     UserUserType     │
          │ (junction table)     │
          │ - UserId             │
          │ - UserTypeId         │
          │ - RoleId             │
          │ - IsEnabled          │
          └──────────┬──────────┘
                     │ inherits
       ┌─────────────┴──────────────┐
       │                            │
┌──────┴────────┐         ┌────────┴───────┐
│DeveloperUserType│       │EmployeeUserType │
│ - DeveloperId  │        │ - EmployeeId    │
│ → Developer    │        │ → Employee      │
└───────────────┘         └────────────────┘
```

---

## Entity Relationships

### UserType

Defines the categories of users available in the system. Stored in the `AuthContext`:

```csharp
// Seeded in AppSeederService
new UserType
{
    Id = Guid.Parse("..."),
    Name = "Developer",
    Code = nameof(DeveloperUserType),  // Links to junction entity type
    IsActive = true,
}
```

### User

Represents an authenticated user. Created during the SSO login flow:

```csharp
// From Sindika.AspNet.Common.Entities
public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string Username { get; set; }
    public bool IsSuper { get; set; }
    // ... audit fields ...
}
```

### UserUserType (Junction — Base)

The base junction entity linking User ↔ UserType ↔ Role. From `Sindika.AspNet.Common.Entities`:

```csharp
public class UserUserType
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid UserTypeId { get; set; }
    public Guid? RoleId { get; set; }
    public bool IsEnabled { get; set; } = true;
    // Navigation properties
    public User? User { get; set; }
    public UserType? UserType { get; set; }
    public Role? Role { get; set; }
}
```

---

## Custom User Type Entities

### Main Entity — `Developer`

Holds the type-specific profile data:

```csharp
[Table("dbs000_developer")]
public class Developer : IBaseEntity
{
    [Key]
    [Column("developer_id")]
    public Guid Id { get; set; }

    [Column("developer_name")]
    [MaxLength(255)]
    public string Name { get; set; } = string.Empty;

    [Column("developer_code")]
    [MaxLength(255)]
    public string Code { get; set; } = string.Empty;

    [Column("developer_phone")]
    public string Phone { get; set; } = string.Empty;

    // ... standard audit fields ...
}
```

### Junction Entity — `DeveloperUserType`

Extends `UserUserType` with a foreign key to the main entity:

```csharp
using System.ComponentModel.DataAnnotations.Schema;
using Sindika.AspNet.Common.Entities;

public class DeveloperUserType : UserUserType, IBaseEntity
{
    [Column("user_usertype_role_developerid")]
    public Guid? DeveloperId { get; set; }

    [ForeignKey(nameof(DeveloperId))]
    public Developer? Developer { get; set; }
}
```

### Key Conventions

1. **Inherits from `UserUserType`** — Not from any base entity class directly
2. **Also implements `IBaseEntity`** — Required for repository compatibility
3. **Column name**: `user_usertype_role_{entityname}id`
4. **Shares the same table** — All junction entities map to `USER_USERTYPE_TABLENAME`

---

## DbContext Registration

Junction entities share a single table and must be explicitly mapped:

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // Map junction entities to shared table
    modelBuilder.Entity<DeveloperUserType>().ToTable(USER_USERTYPE_TABLENAME);
    modelBuilder.Entity<EmployeeUserType>().ToTable(USER_USERTYPE_TABLENAME);

    // Index on foreign keys
    modelBuilder.Entity<DeveloperUserType>().HasIndex(c => new { c.DeveloperId });
    modelBuilder.Entity<EmployeeUserType>().HasIndex(c => new { c.EmployeeId });

    // Index on main entities
    modelBuilder.Entity<Developer>().HasIndex(c => new { c.IsActive, c.Code });
    modelBuilder.Entity<Employee>().HasIndex(c => new { c.IsActive, c.Code });
}
```

---

## User Synchronization During Login

When a user logs in via Keycloak, the `AuthService.SynchronizeUser()` method:

1. **Checks if the user exists** in the local database by email
2. **Creates a new user** if not found
3. **Iterates over Keycloak roles** and for each role:
   - Determines the `UserType` via the role's `UserType.Code` (e.g., `nameof(DeveloperUserType)`)
   - Uses a `switch` statement to create the appropriate type-specific entities:

```csharp
switch (role.UserType?.Code)
{
    case nameof(DeveloperUserType):
        var developer = InitializeDeveloper(user.Name);
        developers.Add(developer);
        developerUserTypes.Add(
            InitializeDeveloperUserType(user, role, developer.Id));
        break;

    case nameof(EmployeeUserType):
        var employee = InitializeEmployee(user.Name);
        employees.Add(employee);
        employeeUserTypes.Add(
            InitializeEmployeeUserType(user, role, employee.Id));
        break;
}
```

4. **For existing users** — Checks which roles already have junction records and only creates new ones
5. **Reuses existing type entities** — If a user already has a `Developer` record, the new junction record points to it

---

## Repository Requirements

Each user type needs its own repositories:

### Repository Interfaces

```csharp
// Application/Interfaces/Repositories/
public interface IDeveloperRepository : IBaseRepository<Developer> { }
public interface IDeveloperUserTypeRepository : IBaseRepository<DeveloperUserType> { }
```

### Repository Implementations

```csharp
// Infrastructure/Repositories/
public class DeveloperRepository : BaseRepository<Developer, Context>, IDeveloperRepository
{
    public DeveloperRepository(IUnitOfWork<Context> unitOfWork) : base(unitOfWork) { }
}

public class DeveloperUserTypeRepository : BaseRepository<DeveloperUserType, Context>,
    IDeveloperUserTypeRepository
{
    public DeveloperUserTypeRepository(IUnitOfWork<Context> unitOfWork) : base(unitOfWork) { }
}
```

### DI Registration

```csharp
// In RepositoryExtensions.AddRepositories()
services.AddScoped<IDeveloperRepository, DeveloperRepository>();
services.AddScoped<IDeveloperUserTypeRepository, DeveloperUserTypeRepository>();
```

---

## BaseUserTypeRoleController

The boilerplate provides a generic controller for user type role management:

```csharp
public abstract class BaseUserTypeRoleController<TRequest, TPaginationDTO>
    : ControllerBase
    where TRequest : UserUserTypeRequest
    where TPaginationDTO : PaginationBaseItem
```

### Provided Endpoints

| Route             | Method | Description                      |
| ----------------- | ------ | -------------------------------- |
| `pagination`      | POST   | Get roles with pagination        |
| `{id}/pagination` | POST   | Get entities for a specific role |

### Usage

Feature controllers inherit from this to provide role-based entity management:

```csharp
[Page("developer", "Developer Management")]
[PrivateScope]
[ApiController]
[Route("api/v1/developer")]
public class DeveloperController
    : BaseUserTypeRoleController<DeveloperRequest, DeveloperPaginationDTO>
{
    public DeveloperController(
        IConfiguration configuration,
        IDeveloperService service)
        : base(configuration, service) { }
}
```

---

## Adding a New User Type

### Step 1: Create the Main Entity

```csharp
[Table("dbs000_manager")]
public class Manager : IBaseEntity
{
    [Key]
    [Column("manager_id")]
    public Guid Id { get; set; } = Guid.CreateVersion7();

    [Column("manager_name")]
    public string Name { get; set; } = string.Empty;

    // ... fields specific to managers ...
    // ... standard audit fields ...
}
```

### Step 2: Create the Junction Entity

```csharp
public class ManagerUserType : UserUserType, IBaseEntity
{
    [Column("user_usertype_role_managerid")]
    public Guid? ManagerId { get; set; }

    [ForeignKey(nameof(ManagerId))]
    public Manager? Manager { get; set; }
}
```

### Step 3: Register in DbContext

```csharp
modelBuilder.Entity<ManagerUserType>().ToTable(USER_USERTYPE_TABLENAME);
modelBuilder.Entity<ManagerUserType>().HasIndex(c => new { c.ManagerId });
modelBuilder.Entity<Manager>().HasIndex(c => new { c.IsActive, c.Code });
```

### Step 4: Create Repositories

Create `IManagerRepository`, `IManagerUserTypeRepository`, `ManagerRepository`, and `ManagerUserTypeRepository`.

### Step 5: Register in DI

```csharp
services.AddScoped<IManagerRepository, ManagerRepository>();
services.AddScoped<IManagerUserTypeRepository, ManagerUserTypeRepository>();
```

### Step 6: Seed UserType and Role

```csharp
new UserType
{
    Id = Guid.Parse("..."),
    Name = "Manager",
    Code = nameof(ManagerUserType),
    IsActive = true,
}
```

### Step 7: Update AuthService

Add a new `case` in the `SynchronizeUser` switch statement:

```csharp
case nameof(ManagerUserType):
    var manager = InitializeManager(user.Name);
    managers.Add(manager);
    managerUserTypes.Add(
        InitializeManagerUserType(user, role, manager.Id));
    break;
```

### Step 8: Create Migration

```bash
dotnet ef migrations add AddManagerUserType
dotnet ef database update
```
