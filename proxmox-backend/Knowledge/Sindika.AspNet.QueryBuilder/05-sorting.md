# Sorting Documentation

## Overview

The `ExpressionBuilder.ApplySorting<T>()` method provides powerful multi-level sorting capabilities with automatic null handling. This ensures consistent sorting behavior where null values are always placed at the end of the result set.

## Method Signature

```csharp
public IQueryable<T> ApplySorting<T>(IQueryable<T> query, PaginationQuery paginationQuery)
```

## Sort Structure

Each sort criteria in `PaginationQuery.Sorts` has the following structure:

```csharp
public class Sort
{
    public string Field { get; set; }      // Property path (e.g., "Name" or "Category.Name")
    public string Direction { get; set; }  // "asc" or "desc"
}
```

## Features

### Sort Direction

| Direction | Description                                      |
| --------- | ------------------------------------------------ |
| `asc`     | Ascending order (A → Z, 0 → 9, oldest → newest)  |
| `desc`    | Descending order (Z → A, 9 → 0, newest → oldest) |

> **Note**: Direction comparison is case-insensitive.

### Automatic Null Handling

The sorting implementation ensures that **null values are always placed last**, regardless of the sort direction:

1. For ascending sort: Non-null values first (sorted), then null values
2. For descending sort: Non-null values first (sorted), then null values

This is achieved by first sorting on a null check expression before applying the actual value sort.

### Multi-Level Sorting

Multiple sort criteria are applied in order:

1. First sort uses `OrderBy` / `OrderByDescending`
2. Subsequent sorts use `ThenBy` / `ThenByDescending`

### Nested Property Sorting

The library supports sorting on nested properties using dot notation:

```csharp
var sorts = new List<Sort>
{
    new Sort { Field = "Category.Name", Direction = "asc" },
    new Sort { Field = "Price", Direction = "desc" }
};
```

## Examples

### Single Field Sorting

```csharp
var paginationQuery = new PaginationQuery
{
    Sorts = new List<Sort>
    {
        new Sort { Field = "CreatedAt", Direction = "desc" }
    },
    Filters = new List<Filter>(),
    Pagination = new Pagination { Page = 1, PageSize = 20 }
};

var sortedQuery = expressionBuilder.ApplySorting(dbContext.Products.AsQueryable(), paginationQuery);
```

### Multi-Level Sorting

```csharp
var paginationQuery = new PaginationQuery
{
    Sorts = new List<Sort>
    {
        // Primary sort: by status ascending
        new Sort { Field = "Status", Direction = "asc" },

        // Secondary sort: by priority descending
        new Sort { Field = "Priority", Direction = "desc" },

        // Tertiary sort: by created date descending
        new Sort { Field = "CreatedAt", Direction = "desc" }
    },
    Filters = new List<Filter>(),
    Pagination = new Pagination { Page = 1, PageSize = 20 }
};

// Results in: ORDER BY Status ASC, Priority DESC, CreatedAt DESC
// with null handling on each field
```

### Nested Property Sorting

```csharp
var paginationQuery = new PaginationQuery
{
    Sorts = new List<Sort>
    {
        new Sort { Field = "Category.Name", Direction = "asc" },
        new Sort { Field = "SubCategory.OrderIndex", Direction = "asc" },
        new Sort { Field = "Product.Name", Direction = "asc" }
    },
    Filters = new List<Filter>(),
    Pagination = new Pagination { Page = 1, PageSize = 20 }
};
```

## Implementation Details

### How Null Handling Works

For each sort field, two ordering operations are applied:

1. **Null Check Order**: Sorts by whether the value is null (`OrderBy`/`ThenBy` with null check)
   - `false` (not null) comes before `true` (null)
   - This ensures non-null values always appear first

2. **Value Sort**: Sorts by the actual property value (`ThenBy`/`ThenByDescending`)
   - Applies the requested ascending or descending direction

```csharp
// For the first sort field:
query = query.OrderBy(x => x.Field == null)     // nulls last
             .ThenBy(x => x.Field);              // actual sort

// For subsequent sort fields:
query = query.ThenBy(x => x.Field2 == null)     // nulls last
             .ThenBy(x => x.Field2);             // actual sort
```

### Supported Property Types

Sorting works with any property type that implements `IComparable`:

- Strings
- Numbers (int, long, decimal, double, float)
- Dates (DateTime, DateTimeOffset)
- GUIDs
- Nullable versions of the above

## SQL Translation

The sorting expressions are translated to SQL by Entity Framework Core:

```sql
-- For: Sort by Name ascending, then by CreatedAt descending
SELECT *
FROM Products
ORDER BY
    CASE WHEN Name IS NULL THEN 1 ELSE 0 END,   -- nulls last
    Name ASC,
    CASE WHEN CreatedAt IS NULL THEN 1 ELSE 0 END,  -- nulls last
    CreatedAt DESC
```

## Error Handling

| Error                       | Cause                                 |
| --------------------------- | ------------------------------------- |
| `InvalidOperationException` | Property not found in the entity type |
| `ArgumentException`         | Invalid property path in dot notation |

## Related Documentation

- [ExpressionBuilder Class](./03-expression-builder.md)
- [Pagination Features](./07-pagination.md)
- [Usage Examples](./10-examples.md)
