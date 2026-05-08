# Domain Layer

## Introduction

The Domain layer contains the core business entities of the application. These are plain C# classes (POCOs) that represent database tables via Entity Framework Core. All entities follow strict naming conventions, implement the `IBaseEntity` interface from `Sindika.AspNet.Common`, and include standardized audit fields.

---

## Entity Location

All entities are placed in:

```
Domain/
└── Entities/
    ├── Example.cs
    ├── Developer.cs
    ├── DeveloperUserType.cs
    ├── Employee.cs
    └── EmployeeUserType.cs
```

**Namespace:** `Sindika.AspNet.{AppCode}.Domain.Entities`

---

## IBaseEntity Interface

Every entity **must** implement the `IBaseEntity` interface from `Sindika.AspNet.Common.Interfaces`. This interface defines the standard contract that `BaseRepository` and `BaseCrudService` depend on.

The `IBaseEntity` interface typically requires these properties:

| Property      | Type              | Description               |
| ------------- | ----------------- | ------------------------- |
| `Id`          | `Guid`            | Primary key               |
| `Name`        | `string`          | Display name              |
| `Code`        | `string`          | Unique business code      |
| `IsActive`    | `bool`            | Soft delete flag          |
| `CreatedDate` | `DateTimeOffset`  | Record creation timestamp |
| `UpdatedDate` | `DateTimeOffset?` | Last update timestamp     |
| `DeletedDate` | `DateTimeOffset?` | Soft deletion timestamp   |
| `CreatedBy`   | `string?`         | Creator's name            |
| `UpdatedBy`   | `string?`         | Last updater's name       |
| `DeletedBy`   | `string?`         | Deleter's name            |

---

## Entity Definition Rules

### 1. Table Name Attribute

Every entity must declare its table name using the `[Table]` attribute with the convention:

```
dbs{appcode}_{entityname}
```

- `{appcode}` — The project application code (e.g., `000`, `001`)
- `{entityname}` — Lowercase entity name

```csharp
[Table("dbs000_example")]
public class Example : IBaseEntity
```

### 2. Column Name Attribute

Every property must have a `[Column]` attribute with the convention:

```
{entityname}_{propertyname}
```

All column names are **lowercase**.

```csharp
[Column("example_name")]
public string Name { get; set; } = string.Empty;
```

### 3. Primary Key

The primary key uses the `[Key]` attribute and follows the convention `{entityname}_id`:

```csharp
[Key]
[Column("example_id")]
public Guid Id { get; set; } = Guid.CreateVersion7();
```

> **Note:** Use `Guid.CreateVersion7()` as the default value for new primary keys. This generates time-ordered GUIDs that are more performant for database indexing.

### 4. Max Length

String properties should have `[MaxLength]` attributes where appropriate:

```csharp
[Column("example_name")]
[MaxLength(255)]
public string Name { get; set; } = string.Empty;
```

### 5. Default Values

Properties should have sensible defaults:

- `string` → `string.Empty`
- `bool IsActive` → `true`
- `DateTimeOffset CreatedDate` → `DateTimeOffset.UtcNow`
- `Guid Id` → `Guid.CreateVersion7()`
- `int` → `0`

---

## Standard Entity Template

Here is the complete template for a standard entity:

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sindika.AspNet.Common.Interfaces;

namespace Sindika.AspNet.{AppCode}.Domain.Entities
{
    [Table("dbs{appcode}_{entityname}")]
    public class {EntityName} : IBaseEntity
    {
        [Key]
        [Column("{entityname}_id")]
        public Guid Id { get; set; } = Guid.CreateVersion7();

        [Column("{entityname}_name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("{entityname}_code")]
        [MaxLength(255)]
        public string Code { get; set; } = string.Empty;

        // --- Custom business properties go here ---

        [Column("{entityname}_description")]
        public string Description { get; set; } = string.Empty;

        [Column("{entityname}_order")]
        public int Order { get; set; } = 0;

        // --- End custom properties ---

        [Column("{entityname}_isactive")]
        public bool IsActive { get; set; } = true;

        [Column("{entityname}_createddate")]
        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;

        [Column("{entityname}_updateddate")]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Column("{entityname}_deleteddate")]
        public DateTimeOffset? DeletedDate { get; set; }

        [Column("{entityname}_createdby")]
        public string? CreatedBy { get; set; }

        [Column("{entityname}_updatedby")]
        public string? UpdatedBy { get; set; }

        [Column("{entityname}_deletedby")]
        public string? DeletedBy { get; set; }
    }
}
```

---

## Concrete Example: `Example` Entity

The `Example` entity serves as the reference implementation:

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sindika.AspNet.Common.Interfaces;

namespace Sindika.AspNet.App000.Domain.Entities
{
    [Table("dbs000_example")]
    public class Example : IBaseEntity
    {
        [Key]
        [Column("example_id")]
        public Guid Id { get; set; } = Guid.CreateVersion7();

        [Column("example_name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("example_code")]
        [MaxLength(255)]
        public string Code { get; set; } = string.Empty;

        [Column("example_description")]
        public string Description { get; set; } = string.Empty;

        [Column("example_order")]
        public int Order { get; set; } = 0;

        [Column("example_isactive")]
        public bool IsActive { get; set; } = true;

        [Column("example_createddate")]
        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;

        [Column("example_updateddate")]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Column("example_deleteddate")]
        public DateTimeOffset? DeletedDate { get; set; }

        [Column("example_createdby")]
        public string? CreatedBy { get; set; }

        [Column("example_updatedby")]
        public string? UpdatedBy { get; set; }

        [Column("example_deletedby")]
        public string? DeletedBy { get; set; }

        // Static constants for seed data references
        public const string ExampleData = "example_data";
        public static Guid ExampleDataGuid = Guid.Parse("019c198e-b59a-77dd-bb80-8cd6a3a6958e");
    }
}
```

---

## Audit Fields

Every entity implementing `IBaseEntity` includes these audit fields:

| Field         | Type              | Set When            | Set By                                      |
| ------------- | ----------------- | ------------------- | ------------------------------------------- |
| `IsActive`    | `bool`            | Creation / Deletion | Service layer (soft delete sets to `false`) |
| `CreatedDate` | `DateTimeOffset`  | Creation            | Default value `DateTimeOffset.UtcNow`       |
| `CreatedBy`   | `string?`         | Creation            | Controller passes `Name` from JWT claims    |
| `UpdatedDate` | `DateTimeOffset?` | Update              | Service layer                               |
| `UpdatedBy`   | `string?`         | Update              | Controller passes `Name` from JWT claims    |
| `DeletedDate` | `DateTimeOffset?` | Soft Delete         | Service layer                               |
| `DeletedBy`   | `string?`         | Soft Delete         | Service layer                               |

> **Important:** Entities are **never physically deleted** from the database. The `DeleteAsync` method in `BaseCrudService` sets `IsActive = false` and populates `DeletedDate` and `DeletedBy`.

---

## Seed Data Constants

Entities that require seeded data should define static constants for their seed GUIDs and codes. This enables referencing seed data across seeders:

```csharp
// Static constants for seed data references
public const string ExampleData = "example_data";
public static Guid ExampleDataGuid = Guid.Parse("019c198e-b59a-77dd-bb80-8cd6a3a6958e");
```

---

## User Type Entities

The boilerplate supports a polymorphic user type system. Each user type has:

1. **A main entity** — Represents the user type's profile data (e.g., `Developer`, `Employee`)
2. **A junction entity** — Links users to their type-specific data (e.g., `DeveloperUserType`, `EmployeeUserType`)

### Main Entity Example: `Developer`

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

### Junction Entity Example: `DeveloperUserType`

```csharp
using Sindika.AspNet.Common.Entities;

public class DeveloperUserType : UserUserType, IBaseEntity
{
    [Column("user_usertype_role_developerid")]
    public Guid? DeveloperId { get; set; }

    [ForeignKey(nameof(DeveloperId))]
    public Developer? Developer { get; set; }
}
```

> **Key Points:**
>
> - Junction entities inherit from `UserUserType` (from `Sindika.AspNet.Common.Entities`)
> - They add a foreign key to the main user type entity
> - The column name follows the pattern `user_usertype_role_{entityname}id`
> - They are mapped to the shared `USER_USERTYPE_TABLENAME` table in the DbContext

For detailed documentation on the User Type system, see `17-user-type-system.md`.

---

## Data Type Guidelines

| C# Type          | PostgreSQL Type       | Usage                              |
| ---------------- | --------------------- | ---------------------------------- |
| `Guid`           | `uuid`                | Primary keys, foreign keys         |
| `string`         | `text` / `varchar(n)` | Text fields (use `[MaxLength]`)    |
| `int`            | `integer`             | Order fields, counters             |
| `bool`           | `boolean`             | Flags (`IsActive`, etc.)           |
| `DateTimeOffset` | `timestamptz`         | Timestamps with timezone           |
| `DateOnly`       | `date`                | Date-only fields (BirthDate, etc.) |
| `decimal`        | `numeric`             | Currency / precise numbers         |
| `JsonElement`    | `jsonb`               | Dynamic JSON data                  |
