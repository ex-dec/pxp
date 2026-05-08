# Sindika.AspNet.QueryBuilder

## Introduction

The **Sindika.AspNet.QueryBuilder** library is a robust .NET library designed to streamline the process of building dynamic queries for ASP.NET Core applications. It provides a comprehensive solution for enabling flexible and efficient data filtering, sorting, and pagination when working with Entity Framework Core and other `IQueryable` providers.

## Purpose

This library eliminates the need for manually constructing complex LINQ expressions by providing a declarative approach to query building. Developers can define filters, sorting rules, and pagination parameters in a structured format, and the library automatically generates the appropriate Expression Trees that can be executed by Entity Framework Core.

## Key Features

| Feature                 | Description                                                                                     |
| ----------------------- | ----------------------------------------------------------------------------------------------- |
| **Dynamic Filtering**   | Apply complex filters with 25+ operators including comparison, string, and date-based operators |
| **Multi-level Sorting** | Sort by multiple fields with automatic null handling (nulls placed last)                        |
| **Full-text Search**    | Case-insensitive search across all string properties, including nested objects                  |
| **Pagination**          | Built-in pagination with total count and metadata support                                       |
| **Expression Trees**    | Generates optimized LINQ Expression Trees for EF Core translation                               |
| **Type Conversion**     | Automatic type conversion for filter values with support for nullable types                     |
| **Debug Tagging**       | Query tagging extensions for debugging and tracing                                              |

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────┐
│                    PaginationQuery                          │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────────────────┐│
│  │   Filters   │ │    Sorts    │ │      Pagination         ││
│  │ (List)      │ │ (List)      │ │ (Page, PageSize)        ││
│  └─────────────┘ └─────────────┘ └─────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                   ExpressionBuilder                         │
│  ┌─────────────────────────────────────────────────────────┐│
│  │ BuildDynamicFilter<T>()  → Expression<Func<T, bool>>    ││
│  │ ApplySorting<T>()        → IQueryable<T>                ││
│  │ BuildPaginationQuery<T>()→ ItemCountResponse<T>         ││
│  │ BuildDynamicPredicate<T>()→ Expression<Func<T, bool>>   ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│              Entity Framework Core                          │
│         (Translates expressions to SQL)                     │
└─────────────────────────────────────────────────────────────┘
```

## Dependencies

The library has the following dependencies:

| Dependency                       | Version | Purpose                                                       |
| -------------------------------- | ------- | ------------------------------------------------------------- |
| `Microsoft.EntityFrameworkCore`  | 9.0.0   | ORM and query provider                                        |
| `Newtonsoft.Json`                | 13.0.3  | JSON serialization support                                    |
| `Sindika.AspNet.RequestResponse` | 1.3.0   | Request/response models (PaginationQuery, Filter, Sort, etc.) |

## Version Information

- **Current Version**: 1.5.0
- **Target Framework**: .NET 9.0
- **License**: MIT
- **Author**: Willy Achmat Fauzi
- **Company**: PT Sinergi Dimensi Informatika

## Namespace

All classes are contained within the following namespace:

```csharp
namespace Sindika.AspNet.QueryBuilder.Builders
```

## Core Classes

| Class                 | Description                                                                     |
| --------------------- | ------------------------------------------------------------------------------- |
| `ExpressionBuilder`   | Main class for building dynamic queries with filtering, sorting, and pagination |
| `QueryableExtensions` | Extension methods for `IQueryable<T>` providing debugging support               |

## Related Documentation

- [Installation Guide](./02-installation.md)
- [ExpressionBuilder Class](./03-expression-builder.md)
- [Filter Operators Reference](./04-filter-operators.md)
- [Sorting Documentation](./05-sorting.md)
- [Search Functionality](./06-search.md)
- [Pagination Features](./07-pagination.md)
- [QueryableExtensions](./08-queryable-extensions.md)
- [Type Conversion](./09-type-conversion.md)
- [Usage Examples](./10-examples.md)
- [API Reference](./11-api-reference.md)
