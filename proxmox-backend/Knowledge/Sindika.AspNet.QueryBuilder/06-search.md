# Search Functionality

## Overview

The `ExpressionBuilder` provides a powerful full-text search capability through the `PaginationQuery.Search` property. This feature enables case-insensitive searching across all string properties of an entity, including nested object properties.

## How It Works

When a `Search` value is provided in the `PaginationQuery`, the library:

1. Scans all public instance properties of the entity type
2. For each **string property**, creates a `Contains` expression (case-insensitive)
3. For each **nested object property**, scans its string properties and includes them in the search
4. Combines all search expressions using `OR` logic
5. Combines the search result with any existing filters using `AND` logic

## Search Properties

| Property                 | Type     | Description                                          |
| ------------------------ | -------- | ---------------------------------------------------- |
| `PaginationQuery.Search` | `string` | The search term to find across all string properties |

## Features

### Case-Insensitive Search

All search comparisons are performed in lowercase for case-insensitive matching:

```csharp
// Entity property: "Product Name"
// Search value: "product"
// Result: MATCH (converted to lowercase for comparison)
```

### Automatic String Property Discovery

The search automatically includes all string properties without explicit configuration:

```csharp
public class Product
{
    public Guid Id { get; set; }              // NOT included (Guid)
    public string Name { get; set; }          // INCLUDED (string)
    public string Description { get; set; }   // INCLUDED (string)
    public string SKU { get; set; }           // INCLUDED (string)
    public decimal Price { get; set; }        // NOT included (decimal)
    public int Stock { get; set; }            // NOT included (int)
}
```

### Nested Property Search (One Level Deep)

For nested object properties, the search includes string properties of the child object:

```csharp
public class Product
{
    public string Name { get; set; }          // INCLUDED
    public Category Category { get; set; }    // Child object scanned
}

public class Category
{
    public string Name { get; set; }          // INCLUDED (from parent's Category property)
    public string Description { get; set; }   // INCLUDED (from parent's Category property)
}
```

> **Note**: Only one level of nesting is supported. Properties of grandchild objects are not included.

### Null Safety for Nested Properties

When searching nested properties, the library adds null checks to prevent NullReferenceException:

```csharp
// Generated expression (conceptual):
// (c.Category != null && c.Category.Name.ToLower().Contains(searchTerm))
```

## Usage Examples

### Basic Search

```csharp
var paginationQuery = new PaginationQuery
{
    Search = "laptop",  // Search for "laptop" in all string properties
    Filters = new List<Filter>(),
    Sorts = new List<Sort>(),
    Pagination = new Pagination { Page = 1, PageSize = 20 }
};

var result = await expressionBuilder.BuildPaginationQuery(paginationQuery, dbContext.Products.AsQueryable());
```

### Search with Filters

Search can be combined with explicit filters. The search result is AND-ed with filter results:

```csharp
var paginationQuery = new PaginationQuery
{
    Search = "gaming",
    Filters = new List<Filter>
    {
        // Only search within active products in Electronics category
        new Filter { Field = "Status", Operator = "eq", Value = "Active" },
        new Filter { Field = "Category.Name", Operator = "eq", Value = "Electronics" }
    },
    Pagination = new Pagination { Page = 1, PageSize = 20 }
};

// SQL equivalent (conceptual):
// WHERE (Status = 'Active' AND Category.Name = 'Electronics')
//   AND (Name LIKE '%gaming%' OR Description LIKE '%gaming%' OR ...)
```

### Search with Sorting

```csharp
var paginationQuery = new PaginationQuery
{
    Search = "phone",
    Sorts = new List<Sort>
    {
        new Sort { Field = "Name", Direction = "asc" }
    },
    Pagination = new Pagination { Page = 1, PageSize = 20 }
};
```

## Implementation Details

### Search Expression Building Process

```
1. Get search term from PaginationQuery.Search
2. Convert search term to lowercase
3. Create parameter expression for entity type T
4. For each property in T:
   a. If string property:
      - Create: property.ToLower().Contains(searchTerm)
      - OR with existing expression
   b. If class property (not string):
      - Add null check: property != null
      - For each string property in the class:
        - Create: property.ChildProperty.ToLower().Contains(searchTerm)
        - AND with null check
        - OR with existing expression
5. Return combined OR expression (or true if no string properties)
```

### Generated Expression Example

For an entity with `Name`, `Description`, and nested `Category.Name`:

```csharp
// Conceptual expression:
x => x.Name.ToLower().Contains("laptop") ||
     x.Description.ToLower().Contains("laptop") ||
     (x.Category != null && x.Category.Name.ToLower().Contains("laptop"))
```

## SQL Translation

Entity Framework Core translates the search expressions to SQL:

```sql
SELECT * FROM Products p
LEFT JOIN Categories c ON p.CategoryId = c.Id
WHERE
    LOWER(p.Name) LIKE '%laptop%'
    OR LOWER(p.Description) LIKE '%laptop%'
    OR (c.Id IS NOT NULL AND LOWER(c.Name) LIKE '%laptop%')
```

## Limitations

| Limitation               | Description                                                         |
| ------------------------ | ------------------------------------------------------------------- |
| Single level nesting     | Only direct child object properties are searched, not grandchildren |
| String properties only   | Non-string properties (numbers, dates) are not included in search   |
| No weighting             | All matching properties are treated equally; no relevance scoring   |
| No partial word matching | Only `Contains` matching; no fuzzy search or stemming               |

## Best Practices

1. **Keep entities focused**: Avoid too many string properties that shouldn't be searchable
2. **Use filters when possible**: For specific field matching, use filters instead of search
3. **Consider indexing**: Ensure database columns included in search have appropriate indexes
4. **Empty search handling**: Empty or whitespace-only search strings are skipped

## Related Documentation

- [ExpressionBuilder Class](./03-expression-builder.md)
- [Filter Operators Reference](./04-filter-operators.md)
- [Pagination Features](./07-pagination.md)
- [Usage Examples](./10-examples.md)
