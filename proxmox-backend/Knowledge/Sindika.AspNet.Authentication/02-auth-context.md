# AuthContext - Database Context

The `AuthContext` class is the Entity Framework Core DbContext that manages all authentication and authorization entities.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Data;
```

## Class Definition

```csharp
public class AuthContext : DbContext
{
    protected static string USER_USERTYPE_TABLENAME = "dbs000_user_usertype_role";
    protected static string USER_USERTYPE_DISCRIMINATOR_COLUMNNAME = "user_usertype_role_discriminator";

    public AuthContext(DbContextOptions<AuthContext> options) : base(options)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        AppContext.SetSwitch("Npgsql.DisableDateTimeInfinityConversions", true);
    }
}
```

## DbSet Entities

The following entities are available through `AuthContext`:

| DbSet                        | Entity                      | Description                                        |
| ---------------------------- | --------------------------- | -------------------------------------------------- |
| `Languages`                  | `Language`                  | Application languages (EN, ID, etc.)               |
| `Zones`                      | `Zone`                      | Timezone definitions                               |
| `Users`                      | `User`                      | User accounts                                      |
| `Roles`                      | `Role`                      | Role definitions                                   |
| `UserTypes`                  | `UserType`                  | User type classifications                          |
| `Profiles`                   | `Profile`                   | Permission profiles                                |
| `RoleProfiles`               | `RoleProfile`               | Role to profile mappings                           |
| `Events`                     | `Event`                     | Action events (view, insert, update, delete, etc.) |
| `Pages`                      | `Page`                      | Application pages/controllers                      |
| `PageEvents`                 | `PageEvent`                 | Available events per page                          |
| `ProfilePageEvents`          | `ProfilePageEvent`          | Profile permissions per page event                 |
| `Menus`                      | `Menu`                      | Application menu structure                         |
| `MenuPageEvents`             | `MenuPageEvent`             | Menu to page event mappings                        |
| `Organizations`              | `Organization`              | Organization hierarchy                             |
| `OrganizationConfigurations` | `OrganizationConfiguration` | Organization settings                              |

## Entity Relationships

```
User ─────────┬──────────── Language
              │
              ├──────────── Zone
              │
              └── UserUserType ──── UserType
                      │
                      └──── Role ──── Organization
                              │
                              └── RoleProfile ──── Profile
                                                     │
                                                     └── ProfilePageEvent
                                                              │
                                               ┌─────────────┴─────────────┐
                                               │                           │
                                             Page                        Event
                                               │
                                            PageEvent
                                               │
                                         MenuPageEvent ──── Menu
```

## Database Indexes

The following indexes are automatically created:

| Entity                      | Indexed Columns                                            |
| --------------------------- | ---------------------------------------------------------- |
| `Language`                  | `IsActive`, `Code`                                         |
| `Zone`                      | `IsActive`                                                 |
| `User`                      | `IsActive`, `Token`, `LanguageId`, `ZoneId`                |
| `Role`                      | `IsActive`, `Code`, `UserTypeId`, `OrganizationId`         |
| `UserType`                  | `IsActive`, `Code`                                         |
| `UserUserType`              | `IsActive`, `UserId`, `UserTypeId`, `RoleId`               |
| `Profile`                   | `IsActive`, `Code`                                         |
| `RoleProfile`               | `IsActive`, `ProfileId`, `RoleId`                          |
| `Event`                     | `IsActive`, `Code`, `IsDefault`                            |
| `Page`                      | `IsActive`, `ClassName`, `Code`                            |
| `PageEvent`                 | `IsActive`, `EventId`, `PageId`, `HasEvent`                |
| `ProfilePageEvent`          | `IsActive`, `EventId`, `PageId`, `ProfileId`               |
| `Menu`                      | `IsActive`, `InternalCode`, `Code`, `Number`, `IsExpanded` |
| `MenuPageEvent`             | `IsActive`, `MenuId`, `PageEventId`                        |
| `Organization`              | `IsActive`, `ParentId`, `Code`                             |
| `OrganizationConfiguration` | `IsActive`, `Code`                                         |

## Extending AuthContext

To add custom entities while inheriting the authentication schema:

```csharp
using Microsoft.EntityFrameworkCore;
using Sindika.AspNet.Authentication.Data;
using Sindika.AspNet.Common.Entities;

namespace MyApp.Data
{
    public class MyAppContext : AuthContext
    {
        public MyAppContext(DbContextOptions<AuthContext> options)
            : base(options)
        {
        }

        // Custom DbSets
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<DeveloperUserType> DeveloperUserTypes => Set<DeveloperUserType>();
        public DbSet<Developer> Developers => Set<Developer>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // IMPORTANT: Call base implementation first
            base.OnModelCreating(modelBuilder);

            // Map custom UserUserType to the same table
            modelBuilder.Entity<DeveloperUserType>().ToTable(USER_USERTYPE_TABLENAME);

            // Add custom indexes
            modelBuilder.Entity<DeveloperUserType>().HasIndex(c => new { c.DeveloperId });
            modelBuilder.Entity<Developer>().HasIndex(c => new { c.IsActive, c.Code });
            modelBuilder.Entity<Product>().HasIndex(p => new { p.IsActive, p.Category });
        }
    }
}
```

## Custom UserUserType Pattern

The library supports extending `UserUserType` for domain-specific relationships using Table Per Hierarchy (TPH) inheritance:

```csharp
using System.ComponentModel.DataAnnotations.Schema;
using Sindika.AspNet.Common.Entities;

namespace MyApp.Entities
{
    /// <summary>
    /// Extended UserUserType with Developer relationship
    /// </summary>
    public class DeveloperUserType : UserUserType, IBaseEntity
    {
        [Column("user_usertype_developerid")]
        public Guid? DeveloperId { get; set; }

        [ForeignKey(nameof(DeveloperId))]
        public Developer? Developer { get; set; }
    }
}
```

## Custom Entity Example

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sindika.AspNet.Common.Entities;

namespace MyApp.Entities
{
    [Table("dbs_developer")]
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

        [Column("developer_isactive")]
        public bool IsActive { get; set; } = true;

        [Column("developer_createddate")]
        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;

        [Column("developer_updateddate")]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Column("developer_deleteddate")]
        public DateTimeOffset? DeletedDate { get; set; }

        [Column("developer_createdby")]
        public string? CreatedBy { get; set; }

        [Column("developer_updatedby")]
        public string? UpdatedBy { get; set; }

        [Column("developer_deletedby")]
        public string? DeletedBy { get; set; }
    }
}
```

## Service Registration with Custom Context

When using a custom context, register it properly:

```csharp
// In Program.cs
builder.Services.AddDbContextFactory<MyAppContext>((serviceProvider, options) =>
{
    var connectionService = serviceProvider.GetRequiredService<PostgresqlConnectionManager>();
    var connectionString = connectionService.GetConnectionString();
    options.UseNpgsql(connectionString);
    options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
});

// Register unit of work with your context
builder.Services.AddScoped<IUnitOfWork<MyAppContext>, UnitOfWork<MyAppContext>>();
```

## Seeded Data

The `SeederService` automatically seeds the following data on application startup:

### Languages

| Id                                     | Code | Name      |
| -------------------------------------- | ---- | --------- |
| `d59d6f96-0389-4f82-bfe5-ef2f125c070f` | EN   | English   |
| `4f3152c7-c43c-4c58-b1e6-9f2e774d4207` | ID   | Indonesia |

### Events

| Id                                     | Code    | Name    |
| -------------------------------------- | ------- | ------- |
| `dcababdf-526c-4ab9-b209-8b72a369e287` | menu    | Menu    |
| `04ea462c-541e-41e8-9bcf-903b355cc06e` | view    | View    |
| `f569826c-675a-4545-a79a-d03c4ab9725b` | insert  | Insert  |
| `057fb6c2-ed81-4af8-afe3-efb151e6dd1e` | update  | Update  |
| `6c6cbbda-6733-4fca-8c24-64ab8cb32b44` | upsert  | Upsert  |
| `d272866f-6628-468e-a60e-e8213d75d837` | delete  | Delete  |
| `a202d88d-d2ac-40b1-a00b-40d2b668ffcc` | history | History |

### Zones

Over 280 timezone definitions are seeded automatically.

## Related Documentation

- [Attributes](03-attributes.md) - Page and Event attributes
- [Hosted Services](11-hosted-services.md) - SeederService and PageEventHostedService
