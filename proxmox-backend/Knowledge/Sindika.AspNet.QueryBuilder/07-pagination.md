# Pagination Features

## Overview

The `ExpressionBuilder.BuildPaginationQuery<T>()` method provides built-in pagination support that efficiently retrieves a subset of records along with the total count. This is essential for implementing paginated lists, tables, and infinite scroll features in applications.

## Pagination Structure

The pagination parameters are provided through the `PaginationQuery.Pagination` property:

```csharp
public class Pagination
{
    public int Page { get; set; }       // Current page number (1-based)
    public int PageSize { get; set; }   // Number of items per page
}
```

## Response Structure

The `BuildPaginationQuery<T>()` method returns an `ItemCountResponse<T>`:

```csharp
public class ItemCountResponse<T>
{
    public List<T> Items { get; set; }  // Paginated items for the current page
    public long Count { get; set; }     // Total count of all matching items
}
```

## Features

### Efficient Total Count

The total count is calculated using `LongCountAsync()` **after** applying filters but **before** applying pagination. This ensures accurate count regardless of page size.

### Skip/Take Implementation

Pagination uses the standard LINQ `Skip()` and `Take()` pattern:

```csharp
// Internal implementation
query = query
    .Skip((paginationQuery.Pagination.Page - 1) * paginationQuery.Pagination.PageSize)
    .Take(paginationQuery.Pagination.PageSize);
```

### Page Numbering

Pages are **1-based** (first page is `Page = 1`, not `Page = 0`).

| Page | PageSize | Skip | Take |
| ---- | -------- | ---- | ---- |
| 1    | 10       | 0    | 10   |
| 2    | 10       | 10   | 10   |
| 3    | 10       | 20   | 10   |
| 1    | 25       | 0    | 25   |
| 2    | 25       | 25   | 25   |

## Usage Examples

### Basic Pagination

```csharp
var paginationQuery = new PaginationQuery
{
    Filters = new List<Filter>(),
    Sorts = new List<Sort>(),
    Pagination = new Pagination { Page = 1, PageSize = 10 }
};

var result = await expressionBuilder.BuildPaginationQuery(paginationQuery, dbContext.Products.AsQueryable());

Console.WriteLine($"Items on page: {result.Items.Count}");
Console.WriteLine($"Total items: {result.Count}");
```

### Pagination with Filters

```csharp
var paginationQuery = new PaginationQuery
{
    Filters = new List<Filter>
    {
        new Filter { Field = "Status", Operator = "eq", Value = "Active" }
    },
    Sorts = new List<Sort>
    {
        new Sort { Field = "CreatedAt", Direction = "desc" }
    },
    Pagination = new Pagination { Page = 2, PageSize = 20 }
};

var result = await expressionBuilder.BuildPaginationQuery(paginationQuery, dbContext.Products.AsQueryable());

// result.Count = total active products (e.g., 150)
// result.Items = 20 products from page 2 (items 21-40)
```

### Calculating Pagination Metadata

```csharp
var result = await expressionBuilder.BuildPaginationQuery(paginationQuery, query);

// Calculate additional pagination metadata
var currentPage = paginationQuery.Pagination.Page;
var pageSize = paginationQuery.Pagination.PageSize;
var totalItems = result.Count;
var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);
var hasNextPage = currentPage < totalPages;
var hasPreviousPage = currentPage > 1;

var paginationInfo = new
{
    CurrentPage = currentPage,
    PageSize = pageSize,
    TotalItems = totalItems,
    TotalPages = totalPages,
    HasNextPage = hasNextPage,
    HasPreviousPage = hasPreviousPage,
    Items = result.Items
};
```

## Execution Flow

```
1. BuildPaginationQuery<T>() called
   |
2. BuildDynamicFilter<T>() - Create filter expression
   |
3. Apply filter to query: query.Where(predicate)
   |
4. ApplySorting<T>() - Apply sorting
   |
5. query.LongCountAsync() - Get total count (ASYNC DB CALL)
   |
6. Apply pagination: query.Skip().Take()
   |
7. query.ToListAsync() - Get paginated items (ASYNC DB CALL)
   |
8. Return ItemCountResponse<T> { Items, Count }
```

## SQL Translation

Entity Framework Core translates pagination to efficient SQL:

```sql
-- For Page = 2, PageSize = 10
SELECT *
FROM Products
WHERE Status = 'Active'
ORDER BY CreatedAt DESC
OFFSET 10 ROWS
FETCH NEXT 10 ROWS ONLY;
```

## Performance Considerations

### Efficient Counting

The `LongCountAsync()` is translated to `SELECT COUNT(*) FROM ...` which is optimized by most databases.

### Avoid Large Page Sizes

Large `PageSize` values can impact performance:

- More data transferred over the network
- Higher memory usage
- Longer database query times

**Recommended**: Keep `PageSize` between 10-100 for most use cases.

### Consider Keyset Pagination

For very large datasets with performance concerns, consider using keyset pagination (cursor-based) instead of offset pagination. This library uses offset pagination.

## Edge Cases

| Scenario                | Behavior                                                   |
| ----------------------- | ---------------------------------------------------------- |
| Page beyond total pages | Returns empty `Items` list, `Count` still accurate         |
| Page = 0                | Behaves as `Skip(-PageSize)`, may cause unexpected results |
| PageSize = 0            | Returns `Count` only, `Items` is empty                     |
| No matching filters     | `Items` is empty, `Count` is 0                             |

## Best Practices

1. **Always validate page number**: Ensure `Page >= 1`
2. **Cap maximum page size**: Prevent requesting too many items
3. **Provide pagination metadata**: Include total pages and navigation info
4. **Use sorting with pagination**: Results without sorting may be inconsistent

```csharp
// Validate and cap pagination parameters
var page = Math.Max(1, paginationQuery.Pagination.Page);
var pageSize = Math.Min(100, Math.Max(1, paginationQuery.Pagination.PageSize));

paginationQuery.Pagination.Page = page;
paginationQuery.Pagination.PageSize = pageSize;
```

## Related Documentation

- [ExpressionBuilder Class](./03-expression-builder.md)
- [Filter Operators Reference](./04-filter-operators.md)
- [Sorting Documentation](./05-sorting.md)
- [Usage Examples](./10-examples.md)
