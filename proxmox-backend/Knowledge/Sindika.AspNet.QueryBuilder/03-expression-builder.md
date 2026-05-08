# ExpressionBuilder Class

## Overview

The `ExpressionBuilder` class is the core component of the Sindika.AspNet.QueryBuilder library. It provides methods for building dynamic LINQ expressions from structured query parameters, enabling flexible filtering, sorting, and pagination of data.

## Namespace

```csharp
namespace Sindika.AspNet.QueryBuilder.Builders
```

## Class Definition

```csharp
public class ExpressionBuilder
{
    public ExpressionBuilder() { }
}
```

## Constructor

| Constructor           | Description                                   |
| --------------------- | --------------------------------------------- |
| `ExpressionBuilder()` | Initializes a new instance with no parameters |

## Public Methods

### BuildPaginationQuery\<T\>

Builds a complete pagination query that applies filtering, sorting, and pagination to an `IQueryable<T>`.

```csharp
public async Task<ItemCountResponse<T>> BuildPaginationQuery<T>(
    PaginationQuery paginationQuery,
    IQueryable<T> query
)
```

#### Parameters

| Parameter         | Type              | Description                                              |
| ----------------- | ----------------- | -------------------------------------------------------- |
| `paginationQuery` | `PaginationQuery` | Contains filters, sorts, pagination, and search criteria |
| `query`           | `IQueryable<T>`   | The source queryable to apply operations to              |

#### Returns

| Type                         | Description                                  |
| ---------------------------- | -------------------------------------------- |
| `Task<ItemCountResponse<T>>` | Contains the paginated items and total count |

#### Behavior

1. Applies all filters from `paginationQuery.Filters` using `BuildDynamicFilter<T>()`
2. Applies sorting from `paginationQuery.Sorts` using `ApplySorting<T>()`
3. Counts total items before pagination using `LongCountAsync()`
4. Applies `Skip()` and `Take()` based on `paginationQuery.Pagination`
5. Executes the query using `ToListAsync()`

#### Example

```csharp
var expressionBuilder = new ExpressionBuilder();

var paginationQuery = new PaginationQuery
{
    Filters = new List<Filter>
    {
        new Filter { Field = "Status", Operator = "eq", Value = "Active" }
    },
    Sorts = new List<Sort>
    {
        new Sort { Field = "CreatedDate", Direction = "desc" }
    },
    Pagination = new Pagination { Page = 1, PageSize = 20 }
};

var result = await expressionBuilder.BuildPaginationQuery(paginationQuery, dbContext.Products.AsQueryable());

// result.Items - List of products for page 1
// result.Count - Total number of matching products (before pagination)
```

---

### BuildDynamicFilter\<T\>

Builds an expression tree from a list of filters that can be applied to an `IQueryable<T>`.

```csharp
public Expression<Func<T, bool>> BuildDynamicFilter<T>(PaginationQuery paginationQuery)
```

#### Parameters

| Parameter         | Type              | Description                                 |
| ----------------- | ----------------- | ------------------------------------------- |
| `paginationQuery` | `PaginationQuery` | Contains filters and optional search string |

#### Returns

| Type                        | Description                                   |
| --------------------------- | --------------------------------------------- |
| `Expression<Func<T, bool>>` | A compiled predicate expression for filtering |

#### Behavior

1. Iterates through all filters in `paginationQuery.Filters`
2. For each filter, navigates nested properties (supports dot notation like `"Category.Name"`)
3. Applies the appropriate operator handler based on `filter.Operator`
4. Combines all filter expressions using `AND` logic
5. If `paginationQuery.Search` is provided, adds search expressions using `AND` logic

#### Example

```csharp
var paginationQuery = new PaginationQuery
{
    Filters = new List<Filter>
    {
        new Filter { Field = "Name", Operator = "cn", Value = "laptop" },
        new Filter { Field = "Price", Operator = "gt", Value = "1000" }
    }
};

var predicate = expressionBuilder.BuildDynamicFilter<Product>(paginationQuery);
var filteredProducts = await dbContext.Products.Where(predicate).ToListAsync();
```

---

### ApplySorting\<T\>

Applies sorting to an `IQueryable<T>` based on the sort criteria in the pagination query.

```csharp
public IQueryable<T> ApplySorting<T>(IQueryable<T> query, PaginationQuery paginationQuery)
```

#### Parameters

| Parameter         | Type              | Description            |
| ----------------- | ----------------- | ---------------------- |
| `query`           | `IQueryable<T>`   | The source queryable   |
| `paginationQuery` | `PaginationQuery` | Contains sort criteria |

#### Returns

| Type            | Description                        |
| --------------- | ---------------------------------- |
| `IQueryable<T>` | The queryable with sorting applied |

#### Behavior

1. Iterates through `paginationQuery.Sorts`
2. For each sort field, first applies a null check to ensure nulls are placed last
3. Then applies the actual sort direction (`asc` or `desc`)
4. Supports multi-level sorting (first sort uses `OrderBy`, subsequent sorts use `ThenBy`)
5. Supports nested property paths using dot notation

#### Example

```csharp
var paginationQuery = new PaginationQuery
{
    Sorts = new List<Sort>
    {
        new Sort { Field = "Category.Name", Direction = "asc" },
        new Sort { Field = "Price", Direction = "desc" }
    }
};

var sortedQuery = expressionBuilder.ApplySorting(dbContext.Products.AsQueryable(), paginationQuery);
```

---

### BuildDynamicPredicate\<T\>

Builds a predicate expression from a dictionary of property-value pairs for equality matching.

```csharp
public Expression<Func<T, bool>> BuildDynamicPredicate<T>(Dictionary<string, object> identifiers)
```

#### Parameters

| Parameter     | Type                         | Description                              |
| ------------- | ---------------------------- | ---------------------------------------- |
| `identifiers` | `Dictionary<string, object>` | Property names and their expected values |

#### Returns

| Type                        | Description                                  |
| --------------------------- | -------------------------------------------- |
| `Expression<Func<T, bool>>` | A predicate expression for equality matching |

#### Behavior

1. For each key-value pair, creates an equality expression
2. Handles `JsonElement` values (from System.Text.Json deserialization)
3. Performs automatic type conversion
4. Combines all equality expressions using `AND` logic

#### Example

```csharp
var identifiers = new Dictionary<string, object>
{
    { "Id", Guid.Parse("550e8400-e29b-41d4-a716-446655440000") },
    { "TenantId", 1 }
};

var predicate = expressionBuilder.BuildDynamicPredicate<Product>(identifiers);
var product = await dbContext.Products.FirstOrDefaultAsync(predicate);
```

---

## Internal Helper Methods

The following private methods are used internally by the public methods:

| Method                        | Purpose                                                  |
| ----------------------------- | -------------------------------------------------------- |
| `BuildSearchExpression<T>()`  | Generates OR expressions for searching string properties |
| `BuildPropertyExpression()`   | Navigates nested properties using dot notation           |
| `CreateNullCheckExpression()` | Creates null check for sorting                           |
| `ConvertValue()`              | Converts filter values to appropriate types              |
| `ParseString()`               | Parses string values to target types                     |
| `ParseJsonElement()`          | Parses System.Text.Json elements to target types         |

## Thread Safety

The `ExpressionBuilder` class is stateless and thread-safe. It can be safely used as a singleton in dependency injection containers.

## Related Documentation

- [Filter Operators Reference](./04-filter-operators.md)
- [Sorting Documentation](./05-sorting.md)
- [Search Functionality](./06-search.md)
- [Pagination Features](./07-pagination.md)
- [Type Conversion](./09-type-conversion.md)
