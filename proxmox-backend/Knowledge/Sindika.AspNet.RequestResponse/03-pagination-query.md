# Pagination and Query Models

This document provides comprehensive documentation for pagination and query-related models in the `Sindika.AspNet.Request` namespace.

---

## Pagination

A simple pagination model containing page number and page size.

### Definition

```csharp
public class Pagination
{
    [JsonPropertyName("page")]
    [DefaultValue(1)]
    public int Page { get; set; }

    [JsonPropertyName("pageSize")]
    [DefaultValue(10)]
    public int PageSize { get; set; }
}
```

### Properties

| Property   | Type  | JSON Name  | Default | Description                         |
| ---------- | ----- | ---------- | ------- | ----------------------------------- |
| `Page`     | `int` | `page`     | 1       | The current page number (1-indexed) |
| `PageSize` | `int` | `pageSize` | 10      | Number of items per page            |

### JSON Structure

```json
{
  "page": 1,
  "pageSize": 10
}
```

### Usage Example

```csharp
var pagination = new Pagination
{
    Page = 2,
    PageSize = 25
};

// Calculate skip for database query
int skip = (pagination.Page - 1) * pagination.PageSize;
int take = pagination.PageSize;

var items = await _context.Products
    .Skip(skip)
    .Take(take)
    .ToListAsync();
```

---

## PaginationQuery

A comprehensive query model that combines pagination, filtering, sorting, and search capabilities.

### Definition

```csharp
public class PaginationQuery
{
    [JsonPropertyName("filter")]
    public List<FilterOption> Filters { get; set; } = new List<FilterOption>();

    [JsonPropertyName("sort")]
    public List<SortOption> Sorts { get; set; } = new List<SortOption>();

    [JsonPropertyName("search")]
    public string Search { get; set; } = string.Empty;

    [JsonPropertyName("expression")]
    public string Expression { get; set; } = string.Empty;

    [JsonPropertyName("pagination")]
    public Pagination Pagination { get; set; } = new Pagination()
    {
        Page = 1,
        PageSize = 100,
    };

    public void AddDefaultSort(string field, string direction);
    public static PaginationQuery DefaultQueryRequest(IBaseQueryRequest request);
}
```

### Properties

| Property     | Type                 | JSON Name    | Default              | Description                       |
| ------------ | -------------------- | ------------ | -------------------- | --------------------------------- |
| `Filters`    | `List<FilterOption>` | `filter`     | Empty list           | Collection of filter conditions   |
| `Sorts`      | `List<SortOption>`   | `sort`       | Empty list           | Collection of sort specifications |
| `Search`     | `string`             | `search`     | `""`                 | Global search term                |
| `Expression` | `string`             | `expression` | `""`                 | Custom filter expression          |
| `Pagination` | `Pagination`         | `pagination` | Page=1, PageSize=100 | Pagination settings               |

### Methods

#### AddDefaultSort

Adds a default sort option only if no sorts are currently specified.

```csharp
public void AddDefaultSort(string field, string direction)
```

| Parameter   | Type     | Description                          |
| ----------- | -------- | ------------------------------------ |
| `field`     | `string` | The field name to sort by            |
| `direction` | `string` | Sort direction (e.g., "asc", "desc") |

#### DefaultQueryRequest

Creates a `PaginationQuery` from an `IBaseQueryRequest` implementation.

```csharp
public static PaginationQuery DefaultQueryRequest(IBaseQueryRequest request)
```

### Nested Interface: IBaseQueryRequest

```csharp
public interface IBaseQueryRequest
{
    public long Start { get; set; }
    public long Limit { get; set; }
}
```

### JSON Structure

```json
{
  "filter": [
    {
      "field": "category",
      "operator": "eq",
      "value": "Electronics"
    },
    {
      "field": "price",
      "operator": "gte",
      "value": "100"
    }
  ],
  "sort": [
    {
      "field": "createdAt",
      "direction": "desc"
    }
  ],
  "search": "laptop",
  "expression": "",
  "pagination": {
    "page": 1,
    "pageSize": 20
  }
}
```

### Usage Example

```csharp
[HttpPost("search")]
public async Task<IActionResult> SearchProducts([FromBody] PaginationQuery query)
{
    // Add default sort if none specified
    query.AddDefaultSort("CreatedAt", "desc");

    var queryable = _context.Products.AsQueryable();

    // Apply search
    if (!string.IsNullOrEmpty(query.Search))
    {
        queryable = queryable.Where(p =>
            p.Name.Contains(query.Search) ||
            p.Description.Contains(query.Search));
    }

    // Apply filters
    foreach (var filter in query.Filters)
    {
        queryable = ApplyFilter(queryable, filter);
    }

    // Apply sorting
    foreach (var sort in query.Sorts)
    {
        queryable = ApplySort(queryable, sort);
    }

    // Get total count
    var totalItems = await queryable.CountAsync();

    // Apply pagination
    var items = await queryable
        .Skip((query.Pagination.Page - 1) * query.Pagination.PageSize)
        .Take(query.Pagination.PageSize)
        .ToListAsync();

    return Ok(new PaginationResponse<ProductDto>
    {
        Pagination = new PaginationInfo
        {
            Page = query.Pagination.Page,
            PageSize = query.Pagination.PageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)query.Pagination.PageSize)
        },
        Items = items
    });
}
```

---

## FilterOption

Represents a single filter condition with field, operator, and value.

### Definition

```csharp
public class FilterOption
{
    [JsonPropertyName("field")]
    public string Field { get; set; } = string.Empty;

    [JsonPropertyName("operator")]
    public string Operator { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;
}
```

### Properties

| Property   | Type     | JSON Name  | Default | Description                     |
| ---------- | -------- | ---------- | ------- | ------------------------------- |
| `Field`    | `string` | `field`    | `""`    | The name of the field to filter |
| `Operator` | `string` | `operator` | `""`    | The comparison operator         |
| `Value`    | `string` | `value`    | `""`    | The value to compare against    |

### Common Operators

| Operator     | Description           | Example                   |
| ------------ | --------------------- | ------------------------- |
| `eq`         | Equal                 | `field == value`          |
| `neq`        | Not equal             | `field != value`          |
| `gt`         | Greater than          | `field > value`           |
| `gte`        | Greater than or equal | `field >= value`          |
| `lt`         | Less than             | `field < value`           |
| `lte`        | Less than or equal    | `field <= value`          |
| `contains`   | Contains substring    | `field.Contains(value)`   |
| `startswith` | Starts with           | `field.StartsWith(value)` |
| `endswith`   | Ends with             | `field.EndsWith(value)`   |
| `in`         | In list               | `list.Contains(field)`    |
| `isnull`     | Is null               | `field == null`           |
| `isnotnull`  | Is not null           | `field != null`           |

### JSON Structure

```json
{
  "field": "status",
  "operator": "eq",
  "value": "Active"
}
```

### Usage Example

```csharp
private IQueryable<Product> ApplyFilter(IQueryable<Product> query, FilterOption filter)
{
    return filter.Operator.ToLower() switch
    {
        "eq" => query.Where(p => EF.Property<string>(p, filter.Field) == filter.Value),
        "neq" => query.Where(p => EF.Property<string>(p, filter.Field) != filter.Value),
        "contains" => query.Where(p => EF.Property<string>(p, filter.Field).Contains(filter.Value)),
        "gt" => query.Where(p => EF.Property<decimal>(p, filter.Field) > decimal.Parse(filter.Value)),
        "gte" => query.Where(p => EF.Property<decimal>(p, filter.Field) >= decimal.Parse(filter.Value)),
        "lt" => query.Where(p => EF.Property<decimal>(p, filter.Field) < decimal.Parse(filter.Value)),
        "lte" => query.Where(p => EF.Property<decimal>(p, filter.Field) <= decimal.Parse(filter.Value)),
        _ => query
    };
}
```

---

## SortOption

Represents a sort specification with field and direction.

### Definition

```csharp
public class SortOption
{
    [JsonPropertyName("field")]
    public string Field { get; set; } = string.Empty;

    [JsonPropertyName("direction")]
    public string Direction { get; set; } = string.Empty;
}
```

### Properties

| Property    | Type     | JSON Name   | Default | Description                         |
| ----------- | -------- | ----------- | ------- | ----------------------------------- |
| `Field`     | `string` | `field`     | `""`    | The name of the field to sort by    |
| `Direction` | `string` | `direction` | `""`    | Sort direction: `"asc"` or `"desc"` |

### JSON Structure

```json
{
  "field": "createdAt",
  "direction": "desc"
}
```

### Usage Example

```csharp
private IQueryable<Product> ApplySort(IQueryable<Product> query, SortOption sort)
{
    var isDescending = sort.Direction.ToLower() == "desc";

    return sort.Field.ToLower() switch
    {
        "name" => isDescending
            ? query.OrderByDescending(p => p.Name)
            : query.OrderBy(p => p.Name),
        "price" => isDescending
            ? query.OrderByDescending(p => p.Price)
            : query.OrderBy(p => p.Price),
        "createdat" => isDescending
            ? query.OrderByDescending(p => p.CreatedAt)
            : query.OrderBy(p => p.CreatedAt),
        _ => query
    };
}
```

### Multiple Sort Example

```csharp
// Sort by category ascending, then by price descending
var query = new PaginationQuery
{
    Sorts = new List<SortOption>
    {
        new SortOption { Field = "Category", Direction = "asc" },
        new SortOption { Field = "Price", Direction = "desc" }
    }
};
```

---

## Complete Integration Example

```csharp
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ProductDbContext _context;

    [HttpPost("query")]
    public async Task<IActionResult> QueryProducts([FromBody] PaginationQuery query)
    {
        // Ensure default sorting
        query.AddDefaultSort("Id", "asc");

        var queryable = _context.Products.AsQueryable();

        // Apply global search
        if (!string.IsNullOrEmpty(query.Search))
        {
            var searchTerm = query.Search.ToLower();
            queryable = queryable.Where(p =>
                p.Name.ToLower().Contains(searchTerm) ||
                p.Sku.ToLower().Contains(searchTerm));
        }

        // Apply filters
        foreach (var filter in query.Filters)
        {
            queryable = ApplyFilter(queryable, filter);
        }

        // Get total count before pagination
        var totalItems = await queryable.CountAsync();

        // Apply sorting
        IOrderedQueryable<Product> orderedQuery = null;
        for (int i = 0; i < query.Sorts.Count; i++)
        {
            var sort = query.Sorts[i];
            if (i == 0)
            {
                orderedQuery = ApplyFirstSort(queryable, sort);
            }
            else
            {
                orderedQuery = ApplyThenSort(orderedQuery, sort);
            }
        }

        // Apply pagination
        var items = await (orderedQuery ?? queryable)
            .Skip((query.Pagination.Page - 1) * query.Pagination.PageSize)
            .Take(query.Pagination.PageSize)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                Category = p.Category
            })
            .ToListAsync();

        // Build response
        return Ok(ResponseHelper.Success<PaginationResponse<ProductDto>, object, object>(
            data: new PaginationResponse<ProductDto>
            {
                Pagination = new PaginationInfo
                {
                    Page = query.Pagination.Page,
                    PageSize = query.Pagination.PageSize,
                    TotalItems = totalItems,
                    TotalPages = (int)Math.Ceiling(totalItems / (double)query.Pagination.PageSize)
                },
                Items = items
            },
            code: "SUC-PRD-001",
            message: "Products retrieved successfully"
        ));
    }
}
```
