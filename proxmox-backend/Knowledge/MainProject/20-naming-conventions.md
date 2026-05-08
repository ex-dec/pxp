# Naming Conventions

## Introduction

Consistent naming is critical for this boilerplate as it enables the generic base classes (`BaseCrudService`, `BaseRepository`, `BaseController`) and Mapster auto-mapping to function correctly. This document consolidates all naming conventions used across the project.

---

## Namespace Convention

```
Sindika.AspNet.{AppCode}.{Layer}.{Sublayer/Feature}
```

| Layer                  | Namespace                                                      | Example                                                     |
| ---------------------- | -------------------------------------------------------------- | ----------------------------------------------------------- |
| Domain                 | `Sindika.AspNet.{AppCode}.Domain.Entities`                     | `Sindika.AspNet.App001.Domain.Entities`                     |
| Infrastructure         | `Sindika.AspNet.{AppCode}.Infrastructure.DataContext`          | `Sindika.AspNet.App001.Infrastructure.DataContext`          |
| Infrastructure         | `Sindika.AspNet.{AppCode}.Infrastructure.Repositories`         | `Sindika.AspNet.App001.Infrastructure.Repositories`         |
| Application DTOs       | `Sindika.AspNet.{AppCode}.Application.DTOs.{Feature}`          | `Sindika.AspNet.App001.Application.DTOs.Product`            |
| Application Interfaces | `Sindika.AspNet.{AppCode}.Application.Interfaces.Services`     | `Sindika.AspNet.App001.Application.Interfaces.Services`     |
| Application Interfaces | `Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories` | `Sindika.AspNet.App001.Application.Interfaces.Repositories` |
| Application Services   | `Sindika.AspNet.{AppCode}.Application.Services`                | `Sindika.AspNet.App001.Application.Services`                |
| Application Seeders    | `Sindika.AspNet.{AppCode}.Application.Seeders`                 | `Sindika.AspNet.App001.Application.Seeders`                 |
| API Controllers        | `Sindika.AspNet.{AppCode}.API.Controllers`                     | `Sindika.AspNet.App001.API.Controllers`                     |
| API Middlewares        | `Sindika.AspNet.{AppCode}.API.Middlewares`                     | `Sindika.AspNet.App001.API.Middlewares`                     |
| API Models             | `Sindika.AspNet.{AppCode}.API.Models.{Feature}`                | `Sindika.AspNet.App001.API.Models.Product`                  |
| Extensions             | `Sindika.AspNet.{AppCode}.Extensions`                          | `Sindika.AspNet.App001.Extensions`                          |
| Common                 | `Sindika.AspNet.{AppCode}.Common.Helpers`                      | `Sindika.AspNet.App001.Common.Helpers`                      |
| Configuration          | `Sindika.AspNet.{AppCode}.Configuration`                       | `Sindika.AspNet.App001.Configuration`                       |

---

## Database Naming

### Table Names

```
dbs{appcode}_{entityname}
```

| Entity      | Table Name         |
| ----------- | ------------------ |
| `Example`   | `dbs000_example`   |
| `Developer` | `dbs000_developer` |
| `Employee`  | `dbs000_employee`  |
| `Product`   | `dbs001_product`   |

- `{appcode}` — Application code digits (e.g., `000`, `001`)
- `{entityname}` — Lowercase entity name

### Column Names

```
{entityname}_{propertyname}
```

| Entity    | Property      | Column Name           |
| --------- | ------------- | --------------------- |
| `Example` | `Id`          | `example_id`          |
| `Example` | `Name`        | `example_name`        |
| `Example` | `Code`        | `example_code`        |
| `Example` | `IsActive`    | `example_isactive`    |
| `Example` | `CreatedDate` | `example_createddate` |
| `Example` | `Description` | `example_description` |

All column names are **lowercase with no separators** between words.

### Standard Audit Column Names

| Property      | Column Pattern         |
| ------------- | ---------------------- |
| `Id`          | `{entity}_id`          |
| `Name`        | `{entity}_name`        |
| `Code`        | `{entity}_code`        |
| `IsActive`    | `{entity}_isactive`    |
| `CreatedDate` | `{entity}_createddate` |
| `UpdatedDate` | `{entity}_updateddate` |
| `DeletedDate` | `{entity}_deleteddate` |
| `CreatedBy`   | `{entity}_createdby`   |
| `UpdatedBy`   | `{entity}_updatedby`   |
| `DeletedBy`   | `{entity}_deletedby`   |

### Foreign Key Column Names

```
{entity}_{referencedentity}id
```

Example: `order_productid` (an Order entity referencing Product)

### UserUserType Junction Column Names

```
user_usertype_role_{entityname}id
```

Example: `user_usertype_role_developerid`

---

## C# File Naming

### By Layer

| Layer          | File Pattern               | Example                   |
| -------------- | -------------------------- | ------------------------- |
| Entity         | `{Entity}.cs`              | `Product.cs`              |
| DbContext      | `Context.cs`               | `Context.cs`              |
| Repo Interface | `I{Entity}Repository.cs`   | `IProductRepository.cs`   |
| Repo Impl      | `{Entity}Repository.cs`    | `ProductRepository.cs`    |
| Svc Interface  | `I{Entity}Service.cs`      | `IProductService.cs`      |
| Svc Impl       | `{Entity}Service.cs`       | `ProductService.cs`       |
| DTO            | `{Entity}DTO.cs`           | `ProductDTO.cs`           |
| Pagination DTO | `{Entity}PaginationDTO.cs` | `ProductPaginationDTO.cs` |
| Param DTO      | `{Entity}Param.cs`         | `ProductParam.cs`         |
| Controller     | `{Entity}Controller.cs`    | `ProductController.cs`    |
| Request Model  | `{Entity}Request.cs`       | `ProductRequest.cs`       |
| Seeder         | `{Entity}Seeder.cs`        | `ProductSeeder.cs`        |

---

## C# Class Naming

| Type                 | Pattern               | Example                |
| -------------------- | --------------------- | ---------------------- |
| Entity               | `{Name}` (PascalCase) | `Product`              |
| Repository Interface | `I{Name}Repository`   | `IProductRepository`   |
| Repository Class     | `{Name}Repository`    | `ProductRepository`    |
| Service Interface    | `I{Name}Service`      | `IProductService`      |
| Service Class        | `{Name}Service`       | `ProductService`       |
| Controller           | `{Name}Controller`    | `ProductController`    |
| DTO                  | `{Name}DTO`           | `ProductDTO`           |
| Pagination DTO       | `{Name}PaginationDTO` | `ProductPaginationDTO` |
| Param DTO            | `{Name}Param`         | `ProductParam`         |
| Request Model        | `{Name}Request`       | `ProductRequest`       |
| Seeder               | `{Name}Seeder`        | `ProductSeeder`        |
| UserType Junction    | `{Name}UserType`      | `DeveloperUserType`    |

---

## API Route Naming

```
api/v1/{resource}
```

| Pattern                        | Method | Example                        |
| ------------------------------ | ------ | ------------------------------ |
| `api/v1/{resource}`            | POST   | `api/v1/product` (create)      |
| `api/v1/{resource}/{id}`       | GET    | `api/v1/product/{id}` (get)    |
| `api/v1/{resource}/{id}`       | PUT    | `api/v1/product/{id}` (update) |
| `api/v1/{resource}/{id}`       | DELETE | `api/v1/product/{id}` (delete) |
| `api/v1/{resource}/pagination` | POST   | `api/v1/product/pagination`    |

- Routes use **lowercase singular** resource names
- Version prefix is `v1`
- Nested resources: `api/v1/{resource}/{id}/{subresource}`

---

## Code Value Naming

Code values stored in the database follow `snake_case`:

```
example_data
developer_role
product_category
admin_role
```

---

## Page and Event Attribute Naming

### `[Page]` Attribute

```
[Page("{entity_lowercase}", "{Entity Display Name}")]
```

| Entity  | Code        | Display Name           |
| ------- | ----------- | ---------------------- |
| Example | `"example"` | `"Example Management"` |
| Product | `"product"` | `"Product Management"` |
| File    | `"file"`    | `"File Management"`    |

### `[Event]` Attribute

Standard event codes:

| Code       | Description       |
| ---------- | ----------------- |
| `"view"`   | Read operations   |
| `"upsert"` | Create and update |
| `"delete"` | Delete operations |

---

## Constant Naming

Constants in `ConstantHelper` follow categorized static readonly patterns:

```csharp
public static class ConstantHelper
{
    // Category: Field types
    public static readonly string FieldTypeText = "text";
    public static readonly string FieldTypeNumber = "number";

    // Category: Relation types
    public static readonly string RelationOneToOne = "one_to_one";
    public static readonly string RelationOneToMany = "one_to_many";

    // Category: Cache key prefixes
    public static readonly string CacheKeyRolePrefix = "role_";
}
```

---

## Folder Structure Naming

| Level             | Convention | Example                              |
| ----------------- | ---------- | ------------------------------------ |
| Layer directories | PascalCase | `API/`, `Application/`, `Domain/`    |
| Sub-directories   | PascalCase | `Controllers/`, `Services/`, `DTOs/` |
| Feature folders   | PascalCase | `DTOs/Product/`, `Models/Product/`   |
| Files             | PascalCase | `ProductService.cs`                  |
