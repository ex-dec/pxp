# API Reference

## Overview

This document provides a complete API reference for all public classes and methods in the Sindika.AspNet.QueryBuilder library.

---

## Namespace: Sindika.AspNet.QueryBuilder.Builders

### ExpressionBuilder Class

Main class for building dynamic LINQ expressions.

```csharp
public class ExpressionBuilder
```

#### Constructor

```csharp
public ExpressionBuilder()
```

Creates a new instance of `ExpressionBuilder`.

---

#### BuildPaginationQuery\<T\>

```csharp
public async Task<ItemCountResponse<T>> BuildPaginationQuery<T>(
    PaginationQuery paginationQuery,
    IQueryable<T> query
)
```

Builds and executes a complete pagination query with filtering, sorting, and pagination.

**Type Parameters:**
| Parameter | Description |
|-----------|-------------|
| `T` | The entity type |

**Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `paginationQuery` | `PaginationQuery` | Query parameters including filters, sorts, search, and pagination |
| `query` | `IQueryable<T>` | The source queryable |

**Returns:**
| Type | Description |
|------|-------------|
| `Task<ItemCountResponse<T>>` | Contains `Items` (paginated results) and `Count` (total matching items) |

**Exceptions:**
| Exception | Condition |
|-----------|-----------|
| `ArgumentException` | Invalid filter field, operator, or value format |

---

#### BuildDynamicFilter\<T\>

```csharp
public Expression<Func<T, bool>> BuildDynamicFilter<T>(
    PaginationQuery paginationQuery
)
```

Builds a filter expression from pagination query parameters.

**Type Parameters:**
| Parameter | Description |
|-----------|-------------|
| `T` | The entity type |

**Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `paginationQuery` | `PaginationQuery` | Contains filters and optional search string |

**Returns:**
| Type | Description |
|------|-------------|
| `Expression<Func<T, bool>>` | A predicate expression for filtering |

**Exceptions:**
| Exception | Condition |
|-----------|-----------|
| `ArgumentException` | Property not found or unsupported operator |

---

#### ApplySorting\<T\>

```csharp
public IQueryable<T> ApplySorting<T>(
    IQueryable<T> query,
    PaginationQuery paginationQuery
)
```

Applies sorting to a queryable based on sort criteria.

**Type Parameters:**
| Parameter | Description |
|-----------|-------------|
| `T` | The entity type |

**Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `query` | `IQueryable<T>` | The source queryable |
| `paginationQuery` | `PaginationQuery` | Contains sort criteria |

**Returns:**
| Type | Description |
|------|-------------|
| `IQueryable<T>` | The queryable with sorting applied |

**Behavior:**

- Null values are always placed last
- Supports multi-level sorting
- Supports nested property paths (dot notation)

---

#### BuildDynamicPredicate\<T\>

```csharp
public Expression<Func<T, bool>> BuildDynamicPredicate<T>(
    Dictionary<string, object> identifiers
)
```

Builds an equality predicate from a dictionary of property-value pairs.

**Type Parameters:**
| Parameter | Description |
|-----------|-------------|
| `T` | The entity type |

**Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `identifiers` | `Dictionary<string, object>` | Property names and their expected values |

**Returns:**
| Type | Description |
|------|-------------|
| `Expression<Func<T, bool>>` | A predicate for equality matching all identifiers |

**Exceptions:**
| Exception | Condition |
|-----------|-----------|
| `ArgumentException` | Property not defined for the type |

---

### QueryableExtensions Class

Extension methods for `IQueryable<T>`.

```csharp
public static class QueryableExtensions
```

---

#### TagWithCallSiteGlobal\<T\>

```csharp
public static IQueryable<T> TagWithCallSiteGlobal<T>(
    this IQueryable<T> source,
    string message = "",
    [CallerFilePath] string filePath = "",
    [CallerLineNumber] int lineNumber = 0,
    [CallerMemberName] string memberName = ""
)
```

Adds a debugging tag to a query with automatic call site information.

**Type Parameters:**
| Parameter | Description |
|-----------|-------------|
| `T` | The entity type |

**Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `source` | `IQueryable<T>` | The source queryable |
| `message` | `string` | Optional custom message (default: empty) |
| `filePath` | `string` | Auto-populated: source file path |
| `lineNumber` | `int` | Auto-populated: line number |
| `memberName` | `string` | Auto-populated: method/property name |

**Returns:**
| Type | Description |
|------|-------------|
| `IQueryable<T>` | The queryable with tag applied |

**Tag Format:**

```
[message] - [filePath]:[lineNumber] ([memberName])
// or without message:
[filePath]:[lineNumber] ([memberName])
```

---

## Input DTOs

> **Note**: These types are from the `Sindika.AspNet.RequestResponse` package.

### PaginationQuery

```csharp
public class PaginationQuery
{
    public List<Filter> Filters { get; set; }
    public List<Sort> Sorts { get; set; }
    public Pagination Pagination { get; set; }
    public string Search { get; set; }
}
```

### Filter

```csharp
public class Filter
{
    public string Field { get; set; }     // Property path (supports dot notation)
    public string Operator { get; set; }  // Operator code (see Filter Operators)
    public string Value { get; set; }     // Filter value as string
}
```

### Sort

```csharp
public class Sort
{
    public string Field { get; set; }      // Property path (supports dot notation)
    public string Direction { get; set; }  // "asc" or "desc"
}
```

### Pagination

```csharp
public class Pagination
{
    public int Page { get; set; }       // Page number (1-based)
    public int PageSize { get; set; }   // Items per page
}
```

---

## Output DTOs

> **Note**: These types are from the `Sindika.AspNet.RequestResponse` package.

### ItemCountResponse\<T\>

```csharp
public class ItemCountResponse<T>
{
    public List<T> Items { get; set; }  // Paginated items
    public long Count { get; set; }     // Total count (before pagination)
}
```

---

## Filter Operators Reference

### Comparison Operators

| Code | Name                  | SQL Equivalent |
| ---- | --------------------- | -------------- |
| `eq` | Equal                 | `= value`      |
| `ne` | Not Equal             | `<> value`     |
| `lt` | Less Than             | `< value`      |
| `le` | Less Than or Equal    | `<= value`     |
| `gt` | Greater Than          | `> value`      |
| `ge` | Greater Than or Equal | `>= value`     |

### Range Operators

| Code | Name        | SQL Equivalent                  |
| ---- | ----------- | ------------------------------- |
| `bt` | Between     | `BETWEEN value1 AND value2`     |
| `nb` | Not Between | `NOT BETWEEN value1 AND value2` |

### Set Operators

| Code  | Name   | SQL Equivalent                 |
| ----- | ------ | ------------------------------ |
| `in`  | In     | `IN (value1, value2, ...)`     |
| `nin` | Not In | `NOT IN (value1, value2, ...)` |

### Null Operators

| Code | Name        | SQL Equivalent |
| ---- | ----------- | -------------- |
| `nu` | Is Null     | `IS NULL`      |
| `nn` | Is Not Null | `IS NOT NULL`  |

### String Operators

| Code   | Name         | SQL Equivalent       |
| ------ | ------------ | -------------------- |
| `cn`   | Contains     | `LIKE '%value%'`     |
| `nc`   | Not Contains | `NOT LIKE '%value%'` |
| `bw`   | Begins With  | `LIKE 'value%'`      |
| `ew`   | Ends With    | `LIKE '%value'`      |
| `like` | Like         | `LIKE '%value%'`     |

### Date Operators

| Code   | Name          | Description                 |
| ------ | ------------- | --------------------------- |
| `dtd`  | Today         | Date equals today (UTC)     |
| `dyd`  | Yesterday     | Date equals yesterday (UTC) |
| `d7d`  | Last 7 Days   | Date within last 7 days     |
| `d30d` | Last 30 Days  | Date within last 30 days    |
| `mtd`  | Month to Date | From start of current month |
| `ytd`  | Year to Date  | From start of current year  |
| `dlmn` | Last N Months | Within last N months        |
| `dnm`  | Next N Months | At least N months from now  |
| `dlnw` | Last N Weeks  | Before N weeks ago          |
| `dnw`  | Next N Weeks  | At least N weeks from now   |
| `dlny` | Last N Years  | Before N years ago          |
| `dny`  | Next N Years  | At least N years from now   |

---

## Supported Property Types

| Type             | Nullable Variant  | Notes                      |
| ---------------- | ----------------- | -------------------------- |
| `string`         | N/A               | Direct comparison          |
| `int`            | `int?`            | 32-bit integer             |
| `long`           | `long?`           | 64-bit integer             |
| `bool`           | `bool?`           | Boolean                    |
| `double`         | `double?`         | Floating-point             |
| `Guid`           | `Guid?`           | Globally unique identifier |
| `DateTime`       | `DateTime?`       | Date and time              |
| `DateTimeOffset` | `DateTimeOffset?` | Date, time, and timezone   |

---

## Exception Types

| Exception                   | Thrown By                | Condition                       |
| --------------------------- | ------------------------ | ------------------------------- |
| `ArgumentException`         | `BuildDynamicFilter`     | Property not found in type      |
| `ArgumentException`         | `BuildDynamicFilter`     | Unsupported operator            |
| `ArgumentException`         | `HandleBetweenOperator`  | Not exactly two values provided |
| `ArgumentException`         | `ParseString`            | Invalid format for target type  |
| `ArgumentException`         | `BuildDynamicPredicate`  | Property not defined for type   |
| `InvalidOperationException` | `HandleContainsOperator` | String method not found         |
| `InvalidOperationException` | `ParseJsonElement`       | Cannot parse to target type     |
| `InvalidOperationException` | `ParseString`            | Unsupported target type         |

---

## Related Documentation

- [Introduction](./01-introduction.md)
- [Installation Guide](./02-installation.md)
- [ExpressionBuilder Class](./03-expression-builder.md)
- [Filter Operators Reference](./04-filter-operators.md)
- [Usage Examples](./10-examples.md)
