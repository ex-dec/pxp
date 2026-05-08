# QueryableExtensions

## Overview

The `QueryableExtensions` class provides extension methods for `IQueryable<T>` that enhance debugging and tracing capabilities when working with Entity Framework Core queries.

## Namespace

```csharp
namespace Sindika.AspNet.QueryBuilder.Builders
```

## Class Definition

```csharp
public static class QueryableExtensions
{
    public static IQueryable<T> TagWithCallSiteGlobal<T>(
        this IQueryable<T> source,
        string message = "",
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        [CallerMemberName] string memberName = "")
}
```

## Methods

### TagWithCallSiteGlobal\<T\>

Adds a debugging tag to an EF Core query that includes the call site information (file path, line number, and method name). This is extremely useful for tracing which part of the code generated a specific SQL query.

#### Signature

```csharp
public static IQueryable<T> TagWithCallSiteGlobal<T>(
    this IQueryable<T> source,
    string message = "",
    [CallerFilePath] string filePath = "",
    [CallerLineNumber] int lineNumber = 0,
    [CallerMemberName] string memberName = ""
)
```

#### Parameters

| Parameter    | Type            | Description                                           |
| ------------ | --------------- | ----------------------------------------------------- |
| `source`     | `IQueryable<T>` | The source queryable to tag                           |
| `message`    | `string`        | Optional custom message to include in the tag         |
| `filePath`   | `string`        | Automatically populated with the source file path     |
| `lineNumber` | `int`           | Automatically populated with the line number          |
| `memberName` | `string`        | Automatically populated with the method/property name |

> **Note**: Parameters `filePath`, `lineNumber`, and `memberName` are automatically populated by the compiler using Caller Info attributes. You should not pass these explicitly.

#### Returns

| Type            | Description                             |
| --------------- | --------------------------------------- |
| `IQueryable<T>` | The same queryable with the tag applied |

#### Tag Format

The generated tag follows this format:

```
// With custom message:
[message] - [filePath]:[lineNumber] ([memberName])

// Without custom message:
[filePath]:[lineNumber] ([memberName])
```

## Usage Examples

### Basic Usage

```csharp
public class ProductService
{
    private readonly AppDbContext _context;

    public async Task<List<Product>> GetActiveProductsAsync()
    {
        return await _context.Products
            .TagWithCallSiteGlobal("GetActiveProducts query")
            .Where(p => p.Status == "Active")
            .ToListAsync();
    }
}
```

Generated SQL comment:

```sql
-- GetActiveProducts query - C:\Projects\MyApp\Services\ProductService.cs:15 (GetActiveProductsAsync)

SELECT * FROM Products WHERE Status = 'Active'
```

### Without Custom Message

```csharp
return await _context.Products
    .TagWithCallSiteGlobal()
    .Where(p => p.IsPublished)
    .ToListAsync();
```

Generated SQL comment:

```sql
-- C:\Projects\MyApp\Services\ProductService.cs:25 (GetPublishedProductsAsync)

SELECT * FROM Products WHERE IsPublished = 1
```

### Combined with BuildPaginationQuery

```csharp
public async Task<ItemCountResponse<Product>> GetProductsAsync(PaginationQuery query)
{
    var taggedQuery = _context.Products
        .TagWithCallSiteGlobal("Products listing query")
        .AsQueryable();

    return await _expressionBuilder.BuildPaginationQuery(query, taggedQuery);
}
```

### Multiple Tags

You can chain multiple tags for complex queries:

```csharp
return await _context.Products
    .TagWithCallSiteGlobal("Initial query")
    .Where(p => p.CategoryId == categoryId)
    .TagWith("After category filter")
    .OrderBy(p => p.Name)
    .ToListAsync();
```

## Benefits

### Debugging

- Easily identify which code generated a specific SQL query in logs
- Trace slow queries back to their source
- Debug complex queries involving multiple services

### Performance Analysis

- Correlate database query logs with application code
- Identify N+1 query problems by seeing multiple similar queries with their sources
- Profile specific code paths

### Error Investigation

- When a database error occurs, the tag helps identify the exact code location
- Useful for production issue investigation

## SQL Output Example

When logging is enabled in EF Core, you'll see the tags in the generated SQL:

```
info: Microsoft.EntityFrameworkCore.Database.Command[20101]
      Executed DbCommand (3ms) [Parameters=[], CommandType='Text', CommandTimeout='30']
      -- GetActiveProducts query - C:\Projects\MyApp\Services\ProductService.cs:15 (GetActiveProductsAsync)

      SELECT [p].[Id], [p].[Name], [p].[Price], [p].[Status]
      FROM [Products] AS [p]
      WHERE [p].[Status] = N'Active'
```

## Configuration for SQL Logging

To see tags in SQL Server logs, ensure you have:

1. **EF Core logging enabled** in your `appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
```

2. **Or configure in DbContext**:

```csharp
optionsBuilder
    .UseSqlServer(connectionString)
    .LogTo(Console.WriteLine, LogLevel.Information);
```

## Comparison with TagWith

| Feature          | `TagWith()`          | `TagWithCallSiteGlobal()` |
| ---------------- | -------------------- | ------------------------- |
| Custom message   | Yes                  | Yes                       |
| Auto file path   | No                   | Yes                       |
| Auto line number | No                   | Yes                       |
| Auto method name | No                   | Yes                       |
| Manual call site | Need to add manually | Automatic                 |

## Related Documentation

- [ExpressionBuilder Class](./03-expression-builder.md)
- [Usage Examples](./10-examples.md)
