# Entities Reference

This document provides documentation for all pre-built entity models in the Sindika.AspNet.Common library.

## Table of Contents

- [Overview](#overview)
- [Core Entities](#core-entities)
- [Authorization Entities](#authorization-entities)
- [Application Entities](#application-entities)
- [Entity Relationships](#entity-relationships)

---

## Overview

All entities implement `IBaseEntity` providing standard audit fields:

```csharp
public interface IBaseEntity
{
    Guid Id { get; set; }
    bool IsActive { get; set; }
    DateTimeOffset CreatedDate { get; set; }
    DateTimeOffset? UpdatedDate { get; set; }
    DateTimeOffset? DeletedDate { get; set; }
    string? CreatedBy { get; set; }
    string? UpdatedBy { get; set; }
    string? DeletedBy { get; set; }
}
```

---

## Core Entities

### User

User authentication and profile entity.

```csharp
public class User : IBaseEntity
{
    // Identity
    public Guid Id { get; set; }
    public string UserName { get; set; }
    public string Email { get; set; }
    public string? PasswordHash { get; set; }

    // Profile
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Avatar { get; set; }

    // Settings
    public Guid? LanguageId { get; set; }
    public Language? Language { get; set; }
    public Guid? ZoneId { get; set; }
    public Zone? Zone { get; set; }

    // Status
    public bool IsSuper { get; set; }
    public DateTimeOffset? LastLoginDate { get; set; }

    // Audit fields
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedDate { get; set; }
    public DateTimeOffset? UpdatedDate { get; set; }
    public DateTimeOffset? DeletedDate { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public string? DeletedBy { get; set; }
}
```

### Organization

Hierarchical organization structure.

```csharp
public class Organization : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string? Description { get; set; }

    // Hierarchy
    public Guid? ParentId { get; set; }
    public Organization? Parent { get; set; }
    public ICollection<Organization>? Children { get; set; }

    // Classification
    public int Level { get; set; }
    public string? Path { get; set; }  // Materialized path

    // Audit fields...
}
```

### Language

Localization support.

```csharp
public class Language : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }  // e.g., "en", "id"
    public string? NativeName { get; set; }
    public bool IsDefault { get; set; }

    // Audit fields...
}
```

### Zone

Timezone management.

```csharp
public class Zone : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }  // IANA timezone ID
    public int UtcOffset { get; set; }  // Offset in minutes
    public string? Abbreviation { get; set; }

    // Audit fields...
}
```

---

## Authorization Entities

### Role

Role definition with organization scope.

```csharp
public class Role : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string? Description { get; set; }

    // Organization scope
    public Guid? OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    // User type
    public Guid? UserTypeId { get; set; }
    public UserType? UserType { get; set; }

    // Related
    public ICollection<RoleProfile>? RoleProfiles { get; set; }
    public ICollection<UserRole>? UserRoles { get; set; }

    // Audit fields...
}
```

### Profile

Permission group/profile.

```csharp
public class Profile : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string? Description { get; set; }

    // Related
    public ICollection<RoleProfile>? RoleProfiles { get; set; }
    public ICollection<ProfilePermission>? ProfilePermissions { get; set; }

    // Audit fields...
}
```

### RoleProfile

Junction table: Role ↔ Profile.

```csharp
public class RoleProfile : IBaseEntity
{
    public Guid Id { get; set; }

    public Guid RoleId { get; set; }
    public Role Role { get; set; }

    public Guid ProfileId { get; set; }
    public Profile Profile { get; set; }

    // Audit fields...
}
```

### UserRole

Junction table: User ↔ Role with organization context.

```csharp
public class UserRole : IBaseEntity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; }

    public Guid RoleId { get; set; }
    public Role Role { get; set; }

    public Guid? OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public bool IsDefault { get; set; }

    // Audit fields...
}
```

### Permission

Granular permission definition.

```csharp
public class Permission : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string? Description { get; set; }

    // Categorization
    public string? Module { get; set; }
    public string? Action { get; set; }  // Read, Write, Delete, etc.

    // Related
    public ICollection<ProfilePermission>? ProfilePermissions { get; set; }

    // Audit fields...
}
```

### ProfilePermission

Junction table: Profile ↔ Permission.

```csharp
public class ProfilePermission : IBaseEntity
{
    public Guid Id { get; set; }

    public Guid ProfileId { get; set; }
    public Profile Profile { get; set; }

    public Guid PermissionId { get; set; }
    public Permission Permission { get; set; }

    // Audit fields...
}
```

### UserType

User classification (e.g., Admin, Staff, Customer).

```csharp
public class UserType : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string? Description { get; set; }

    // Related
    public ICollection<Role>? Roles { get; set; }

    // Audit fields...
}
```

---

## Application Entities

### Menu

Application menu/navigation.

```csharp
public class Menu : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string? Icon { get; set; }
    public string? Url { get; set; }

    // Hierarchy
    public Guid? ParentId { get; set; }
    public Menu? Parent { get; set; }
    public ICollection<Menu>? Children { get; set; }

    // Display
    public int Order { get; set; }
    public bool IsVisible { get; set; }

    // Related
    public ICollection<MenuProfile>? MenuProfiles { get; set; }

    // Audit fields...
}
```

### MenuProfile

Junction table: Menu ↔ Profile (menu visibility by profile).

```csharp
public class MenuProfile : IBaseEntity
{
    public Guid Id { get; set; }

    public Guid MenuId { get; set; }
    public Menu Menu { get; set; }

    public Guid ProfileId { get; set; }
    public Profile Profile { get; set; }

    // Audit fields...
}
```

### Calendar

Calendar/holiday management.

```csharp
public class Calendar : IBaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public DateOnly Date { get; set; }
    public string? Description { get; set; }

    // Classification
    public CalendarType Type { get; set; }  // Holiday, Event, etc.
    public bool IsWorkingDay { get; set; }

    // Scope
    public Guid? OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    // Audit fields...
}
```

### Notification

User notification.

```csharp
public class Notification : IBaseEntity
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public string? Body { get; set; }
    public string? Data { get; set; }  // JSON payload

    // Targeting
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    // Status
    public bool IsRead { get; set; }
    public DateTimeOffset? ReadDate { get; set; }

    // Type
    public NotificationType Type { get; set; }

    // Audit fields...
}
```

### AuditLog

System audit log.

```csharp
public class AuditLog : IBaseEntity
{
    public Guid Id { get; set; }

    // Actor
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string? IpAddress { get; set; }

    // Action
    public string Action { get; set; }  // Create, Update, Delete, Login, etc.
    public string EntityType { get; set; }
    public Guid? EntityId { get; set; }

    // Data
    public string? OldValues { get; set; }  // JSON
    public string? NewValues { get; set; }  // JSON

    // Context
    public string? Module { get; set; }
    public string? Page { get; set; }

    // Audit fields...
}
```

### Setting

Application settings/configuration.

```csharp
public class Setting : IBaseEntity
{
    public Guid Id { get; set; }
    public string Key { get; set; }
    public string? Value { get; set; }
    public string? Description { get; set; }

    // Type
    public SettingType Type { get; set; }  // String, Number, Boolean, Json

    // Scope
    public Guid? OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    // Audit fields...
}
```

---

## Entity Relationships

```
┌──────────────────────────────────────────────────────────────────────┐
│                           User                                        │
│     ┌─────────────────┬─────────────────┬────────────────────┐       │
│     │                 │                 │                    │       │
│     ▼                 ▼                 ▼                    ▼       │
│ Language           Zone            UserRole           Notification   │
│                                        │                             │
│                                        ▼                             │
│                                      Role ◄─────── UserType          │
│                                        │                             │
│                              ┌─────────┴─────────┐                   │
│                              ▼                   ▼                   │
│                        Organization          RoleProfile             │
│                              │                   │                   │
│                              ▼                   ▼                   │
│                       (Self-referencing)     Profile                 │
│                                                  │                   │
│                                        ┌─────────┴─────────┐         │
│                                        ▼                   ▼         │
│                                   MenuProfile      ProfilePermission │
│                                        │                   │         │
│                                        ▼                   ▼         │
│                                      Menu            Permission      │
│                                        │                             │
│                                        ▼                             │
│                               (Self-referencing)                     │
└──────────────────────────────────────────────────────────────────────┘
```
