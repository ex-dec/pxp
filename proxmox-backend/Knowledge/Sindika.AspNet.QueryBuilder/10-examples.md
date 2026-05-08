# Usage Examples

## Overview

This document provides comprehensive examples demonstrating how to use the Sindika.AspNet.QueryBuilder library in various real-world scenarios.

## Prerequisites

All examples assume the following setup:

```csharp
using Sindika.AspNet.QueryBuilder.Builders;
using Sindika.AspNet.Request;
using Sindika.AspNet.Response;

// Sample entities
public class Product
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public string SKU { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public string Status { get; set; }
    public bool IsPublished { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid CategoryId { get; set; }
    public Category Category { get; set; }
}

public class Category
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
}
```

---

## Example 1: Basic Filtering and Pagination

Retrieve active products with pagination:

```csharp
public async Task<ItemCountResponse<Product>> GetActiveProductsAsync(int page, int pageSize)
{
    var expressionBuilder = new ExpressionBuilder();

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
        Pagination = new Pagination { Page = page, PageSize = pageSize }
    };

    return await expressionBuilder.BuildPaginationQuery(
        paginationQuery,
        _context.Products.AsQueryable()
    );
}
```

---

## Example 2: Complex Multi-Filter Query

Find products with multiple conditions:

```csharp
public async Task<ItemCountResponse<Product>> SearchProductsAsync(
    string? category = null,
    decimal? minPrice = null,
    decimal? maxPrice = null,
    bool? inStock = null)
{
    var filters = new List<Filter>();

    // Category filter
    if (!string.IsNullOrEmpty(category))
    {
        filters.Add(new Filter
        {
            Field = "Category.Name",
            Operator = "eq",
            Value = category
        });
    }

    // Price range filter
    if (minPrice.HasValue && maxPrice.HasValue)
    {
        filters.Add(new Filter
        {
            Field = "Price",
            Operator = "bt",
            Value = $"{minPrice}, {maxPrice}"
        });
    }
    else if (minPrice.HasValue)
    {
        filters.Add(new Filter
        {
            Field = "Price",
            Operator = "ge",
            Value = minPrice.Value.ToString()
        });
    }
    else if (maxPrice.HasValue)
    {
        filters.Add(new Filter
        {
            Field = "Price",
            Operator = "le",
            Value = maxPrice.Value.ToString()
        });
    }

    // Stock filter
    if (inStock == true)
    {
        filters.Add(new Filter
        {
            Field = "Stock",
            Operator = "gt",
            Value = "0"
        });
    }

    // Always exclude deleted products
    filters.Add(new Filter
    {
        Field = "DeletedAt",
        Operator = "nu",
        Value = ""
    });

    var paginationQuery = new PaginationQuery
    {
        Filters = filters,
        Sorts = new List<Sort>
        {
            new Sort { Field = "Name", Direction = "asc" }
        },
        Pagination = new Pagination { Page = 1, PageSize = 20 }
    };

    var expressionBuilder = new ExpressionBuilder();
    return await expressionBuilder.BuildPaginationQuery(
        paginationQuery,
        _context.Products
            .Include(p => p.Category)
            .AsQueryable()
    );
}
```

---

## Example 3: Full-Text Search with Filters

Search products by keyword while applying category filter:

```csharp
public async Task<ItemCountResponse<Product>> SearchByKeywordAsync(
    string keyword,
    string? categoryName = null)
{
    var filters = new List<Filter>
    {
        new Filter { Field = "Status", Operator = "eq", Value = "Active" }
    };

    if (!string.IsNullOrEmpty(categoryName))
    {
        filters.Add(new Filter
        {
            Field = "Category.Name",
            Operator = "eq",
            Value = categoryName
        });
    }

    var paginationQuery = new PaginationQuery
    {
        Search = keyword,  // Searches Name, Description, SKU, Category.Name, etc.
        Filters = filters,
        Sorts = new List<Sort>
        {
            new Sort { Field = "Name", Direction = "asc" }
        },
        Pagination = new Pagination { Page = 1, PageSize = 20 }
    };

    var expressionBuilder = new ExpressionBuilder();
    return await expressionBuilder.BuildPaginationQuery(
        paginationQuery,
        _context.Products
            .Include(p => p.Category)
            .AsQueryable()
    );
}
```

---

## Example 4: Date-Based Filtering

Get products created in the last 30 days:

```csharp
public async Task<ItemCountResponse<Product>> GetRecentProductsAsync()
{
    var paginationQuery = new PaginationQuery
    {
        Filters = new List<Filter>
        {
            new Filter { Field = "CreatedAt", Operator = "d30d", Value = "" },
            new Filter { Field = "Status", Operator = "eq", Value = "Active" }
        },
        Sorts = new List<Sort>
        {
            new Sort { Field = "CreatedAt", Direction = "desc" }
        },
        Pagination = new Pagination { Page = 1, PageSize = 50 }
    };

    var expressionBuilder = new ExpressionBuilder();
    return await expressionBuilder.BuildPaginationQuery(
        paginationQuery,
        _context.Products.AsQueryable()
    );
}
```

---

## Example 5: Using In Operator for Multiple Values

Get products in specific categories:

```csharp
public async Task<ItemCountResponse<Product>> GetProductsByCategoriesAsync(
    List<string> categoryNames)
{
    var paginationQuery = new PaginationQuery
    {
        Filters = new List<Filter>
        {
            new Filter
            {
                Field = "Category.Name",
                Operator = "in",
                Value = string.Join(", ", categoryNames)
            },
            new Filter { Field = "Status", Operator = "ne", Value = "Deleted" }
        },
        Sorts = new List<Sort>
        {
            new Sort { Field = "Category.Name", Direction = "asc" },
            new Sort { Field = "Name", Direction = "asc" }
        },
        Pagination = new Pagination { Page = 1, PageSize = 100 }
    };

    var expressionBuilder = new ExpressionBuilder();
    return await expressionBuilder.BuildPaginationQuery(
        paginationQuery,
        _context.Products.Include(p => p.Category).AsQueryable()
    );
}

// Usage:
// var result = await GetProductsByCategoriesAsync(new List<string>
// {
//     "Electronics", "Computers", "Accessories"
// });
```

---

## Example 6: String Pattern Matching

Find products with specific name patterns:

```csharp
public async Task<ItemCountResponse<Product>> SearchByNamePatternAsync(
    string? startsWith = null,
    string? contains = null,
    string? endsWith = null)
{
    var filters = new List<Filter>();

    if (!string.IsNullOrEmpty(startsWith))
    {
        filters.Add(new Filter
        {
            Field = "Name",
            Operator = "bw",  // Begins With
            Value = startsWith
        });
    }

    if (!string.IsNullOrEmpty(contains))
    {
        filters.Add(new Filter
        {
            Field = "Name",
            Operator = "cn",  // Contains
            Value = contains
        });
    }

    if (!string.IsNullOrEmpty(endsWith))
    {
        filters.Add(new Filter
        {
            Field = "Name",
            Operator = "ew",  // Ends With
            Value = endsWith
        });
    }

    var paginationQuery = new PaginationQuery
    {
        Filters = filters,
        Sorts = new List<Sort>
        {
            new Sort { Field = "Name", Direction = "asc" }
        },
        Pagination = new Pagination { Page = 1, PageSize = 20 }
    };

    var expressionBuilder = new ExpressionBuilder();
    return await expressionBuilder.BuildPaginationQuery(
        paginationQuery,
        _context.Products.AsQueryable()
    );
}
```

---

## Example 7: Multi-Level Sorting

Sort products by multiple criteria:

```csharp
public async Task<ItemCountResponse<Product>> GetSortedProductsAsync()
{
    var paginationQuery = new PaginationQuery
    {
        Filters = new List<Filter>
        {
            new Filter { Field = "Status", Operator = "eq", Value = "Active" }
        },
        Sorts = new List<Sort>
        {
            // Primary: by category name ascending
            new Sort { Field = "Category.Name", Direction = "asc" },
            // Secondary: by price descending (expensive first)
            new Sort { Field = "Price", Direction = "desc" },
            // Tertiary: by name ascending
            new Sort { Field = "Name", Direction = "asc" }
        },
        Pagination = new Pagination { Page = 1, PageSize = 50 }
    };

    var expressionBuilder = new ExpressionBuilder();
    return await expressionBuilder.BuildPaginationQuery(
        paginationQuery,
        _context.Products.Include(p => p.Category).AsQueryable()
    );
}
```

---

## Example 8: Using BuildDynamicPredicate for Single Entity Lookup

Find a specific entity by composite key:

```csharp
public async Task<Product?> GetProductByCompositeKeyAsync(
    Guid id,
    Guid tenantId)
{
    var identifiers = new Dictionary<string, object>
    {
        { "Id", id },
        { "TenantId", tenantId }
    };

    var expressionBuilder = new ExpressionBuilder();
    var predicate = expressionBuilder.BuildDynamicPredicate<Product>(identifiers);

    return await _context.Products
        .Where(predicate)
        .Include(p => p.Category)
        .FirstOrDefaultAsync();
}
```

---

## Example 9: Using BuildDynamicFilter Only

Apply filters without pagination:

```csharp
public async Task<List<Product>> GetAllMatchingProductsAsync(
    List<Filter> filters)
{
    var paginationQuery = new PaginationQuery
    {
        Filters = filters,
        Sorts = new List<Sort>(),
        Pagination = new Pagination { Page = 1, PageSize = 1000 }  // Get all
    };

    var expressionBuilder = new ExpressionBuilder();

    // Use BuildDynamicFilter directly if you don't need count
    var predicate = expressionBuilder.BuildDynamicFilter<Product>(paginationQuery);

    return await _context.Products
        .Where(predicate)
        .ToListAsync();
}
```

---

## Example 10: Debug Tagging with QueryableExtensions

Add debug tags to track queries:

```csharp
public async Task<ItemCountResponse<Product>> GetProductsWithDebuggingAsync(
    PaginationQuery query)
{
    var expressionBuilder = new ExpressionBuilder();

    var taggedQuery = _context.Products
        .TagWithCallSiteGlobal("Products API Query")
        .Include(p => p.Category)
        .AsQueryable();

    return await expressionBuilder.BuildPaginationQuery(query, taggedQuery);
}

// SQL output will include:
// -- Products API Query - C:\...\ProductService.cs:123 (GetProductsWithDebuggingAsync)
```

---

## Example 11: ASP.NET Core Controller Integration

Complete controller example:

```csharp
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ExpressionBuilder _expressionBuilder;

    public ProductsController(AppDbContext context, ExpressionBuilder expressionBuilder)
    {
        _context = context;
        _expressionBuilder = expressionBuilder;
    }

    [HttpGet]
    public async Task<ActionResult<ItemCountResponse<ProductDto>>> GetProducts(
        [FromQuery] PaginationQuery query)
    {
        try
        {
            // Validate pagination
            if (query.Pagination.Page < 1)
                query.Pagination.Page = 1;
            if (query.Pagination.PageSize < 1 || query.Pagination.PageSize > 100)
                query.Pagination.PageSize = 20;

            var result = await _expressionBuilder.BuildPaginationQuery(
                query,
                _context.Products
                    .Include(p => p.Category)
                    .TagWithCallSiteGlobal()
                    .AsQueryable()
            );

            // Map to DTOs
            var response = new ItemCountResponse<ProductDto>
            {
                Items = result.Items.Select(p => new ProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    CategoryName = p.Category?.Name
                }).ToList(),
                Count = result.Count
            };

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
    }
}
```

---

## Example 12: Date Range Filtering for Reports

Generate report for a specific period:

```csharp
public async Task<ItemCountResponse<Product>> GetProductsForReportAsync(
    DateTimeOffset startDate,
    DateTimeOffset endDate)
{
    var paginationQuery = new PaginationQuery
    {
        Filters = new List<Filter>
        {
            new Filter
            {
                Field = "CreatedAt",
                Operator = "bt",
                Value = $"{startDate:O}, {endDate:O}"
            },
            new Filter { Field = "Status", Operator = "ne", Value = "Deleted" }
        },
        Sorts = new List<Sort>
        {
            new Sort { Field = "CreatedAt", Direction = "asc" }
        },
        Pagination = new Pagination { Page = 1, PageSize = 10000 }
    };

    var expressionBuilder = new ExpressionBuilder();
    return await expressionBuilder.BuildPaginationQuery(
        paginationQuery,
        _context.Products.AsQueryable()
    );
}
```

## Related Documentation

- [ExpressionBuilder Class](./03-expression-builder.md)
- [Filter Operators Reference](./04-filter-operators.md)
- [Sorting Documentation](./05-sorting.md)
- [Search Functionality](./06-search.md)
- [Pagination Features](./07-pagination.md)
- [API Reference](./11-api-reference.md)
