# Utilities & Helpers Reference

This document provides documentation for utility classes, models, and helper functions in the Sindika.AspNet.Common library.

## Table of Contents

- [Utilities](#utilities)
  - [PaginationUtils](#paginationutils)
  - [CalendarUtils](#calendarutils)
  - [WorkflowDecoratorFactory](#workflowdecoratorfactory)
  - [InterfaceAttributeResolver](#interfaceattributeresolver)
- [Models](#models)
  - [UserContext](#usercontext)
  - [TransactionOption](#transactionoption)
- [Parsers](#parsers)
  - [DynamicParser](#dynamicparser)
- [Extension Methods](#extension-methods)
  - [ServiceCollectionExtensions](#servicecollectionextensions)

---

## Utilities

### PaginationUtils

**Namespace:** `Sindika.AspNet.Common.Utilities`

Helper for building paginated responses.

```csharp
public static class PaginationUtils
{
    public static PaginationQuery TryGetFromHttpContext(HttpContext context);

    public static PaginationResponse<T> GenerateResponse<T>(
        PaginationQuery query,
        List<T> items,
        int totalItems) where T : PaginationBaseItem;

    public static PaginationResponse<T> GenerateResponse<T>(
        PaginationQuery query,
        List<T> items,
        long totalItems);

    public static PaginationResponse<T> GenerateResponseWithIndex<T>(
        PaginationQuery query,
        List<T> items,
        long totalItems) where T : PaginationBaseItem;
}
```

**Methods:**

| Method                      | Description                                        |
| --------------------------- | -------------------------------------------------- |
| `TryGetFromHttpContext`     | Retrieves `PaginationQuery` from HttpContext.Items |
| `GenerateResponse`          | Creates `PaginationResponse` from items and count  |
| `GenerateResponseWithIndex` | Same as above but auto-assigns `Index` property    |

**Usage:**

```csharp
public async Task<IActionResult> GetProducts([FromQuery] PaginationQuery query)
{
    var itemsWithCount = await _repository.GetPaginationAsync(query);

    var response = PaginationUtils.GenerateResponseWithIndex(
        query,
        itemsWithCount.Items.Adapt<List<ProductPaginationDTO>>(),
        itemsWithCount.Count);

    return Ok(response);
}
```

---

### CalendarUtils

**Namespace:** `Sindika.AspNet.Common.Utilities`

Helper for date and calendar operations.

```csharp
public static class CalendarUtils
{
    public static bool IsWorkingDay(DateOnly date, IEnumerable<Calendar> holidays);
    public static DateOnly GetNextWorkingDay(DateOnly date, IEnumerable<Calendar> holidays);
    public static int GetWorkingDaysBetween(DateOnly start, DateOnly end, IEnumerable<Calendar> holidays);
}
```

---

### WorkflowDecoratorFactory

**Namespace:** `Sindika.AspNet.Common.Utilities`

Factory for creating workflow-aware service decorators.

```csharp
public static class WorkflowDecoratorFactory
{
    public static TInterface Create<TInterface, TContext>(
        TInterface inner,
        IUnitOfWork<TContext> unitOfWork,
        ILoggerFactory loggerFactory)
        where TContext : DbContext
        where TInterface : class;
}
```

**Usage:**

```csharp
// In DI registration
builder.Services.AddScoped<IProductService>(sp =>
{
    var inner = new ProductService(
        sp.GetRequiredService<IConfiguration>(),
        sp.GetRequiredService<ILogger<ProductService>>(),
        sp.GetRequiredService<IUnitOfWork<AppDbContext>>(),
        sp.GetRequiredService<IProductRepository>(),
        sp.GetRequiredService<IUserContextAccessor>(),
        sp.GetRequiredService<IDynamicParser>());

    return WorkflowDecoratorFactory.Create<IProductService, AppDbContext>(
        inner,
        sp.GetRequiredService<IUnitOfWork<AppDbContext>>(),
        sp.GetRequiredService<ILoggerFactory>());
});
```

---

### InterfaceAttributeResolver

**Namespace:** `Sindika.AspNet.Common.Utilities`

Resolves attributes from interface methods.

```csharp
public static class InterfaceAttributeResolver
{
    public static bool HasAttribute<TAttribute>(
        Type interfaceType,
        MethodInfo implementationMethod)
        where TAttribute : Attribute;
}
```

**Usage:**

```csharp
// Check if interface method has [NonTransactional] attribute
var hasAttribute = InterfaceAttributeResolver.HasAttribute<NonTransactionalAttribute>(
    typeof(IProductService),
    methodInfo);
```

---

## Models

### UserContext

**Namespace:** `Sindika.AspNet.Common.Models`

User context extracted from JWT claims and HTTP headers.

```csharp
public class UserContext
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Id { get; set; } = string.Empty;
    public string RoleActive { get; set; } = string.Empty;
    public string Page { get; set; } = string.Empty;
    public string Event { get; set; } = string.Empty;
    public bool IsSuper { get; set; } = false;
    public IEnumerable<string> Roles { get; set; } = Array.Empty<string>();
}
```

**Properties:**

| Property     | Source                               | Description              |
| ------------ | ------------------------------------ | ------------------------ |
| `Id`         | `user_id` claim                      | User identifier          |
| `Name`       | `name` claim                         | Display name             |
| `Email`      | `email` claim                        | Email address            |
| `FirstName`  | `given_name` claim                   | First name               |
| `LastName`   | `surname` claim                      | Last name                |
| `Roles`      | `role` claims (all)                  | All assigned roles       |
| `RoleActive` | `X-Role-Active` header or first role | Currently active role    |
| `IsSuper`    | `is_super` claim                     | Super admin flag         |
| `Page`       | Set via `SetPage()`                  | Current page (auditing)  |
| `Event`      | Set via `SetEvent()`                 | Current event (auditing) |

---

### TransactionOption

**Namespace:** `Sindika.AspNet.Common.Models`

Configuration for transaction behavior.

```csharp
public class TransactionOption
{
    public bool RollbackOnFailure { get; set; } = true;
}
```

**Registration:**

```csharp
// Enable transactions (default)
builder.Services.AddScoped<TransactionOption>();

// Disable transactions globally
builder.Services.AddScoped<TransactionOption>(_ => new TransactionOption
{
    RollbackOnFailure = false
});

// Configure per-request
builder.Services.AddScoped<TransactionOption>(sp =>
{
    var context = sp.GetRequiredService<IHttpContextAccessor>().HttpContext;
    var disableTransaction = context?.Request.Headers["X-Disable-Transaction"].FirstOrDefault();

    return new TransactionOption
    {
        RollbackOnFailure = disableTransaction != "true"
    };
});
```

---

## Parsers

### DynamicParser

**Namespace:** `Sindika.AspNet.Common.Parsers`

Parses string expressions to LINQ Expression trees using DynamicExpresso.

```csharp
public class DynamicParser : IDynamicParser
{
    public DynamicParser(IExpressionInterpreterFactory factory);

    public Expression<Func<T, bool>> ParseAsExpression<T>(string expressionText);
}
```

**Expression Syntax:**

Entity properties are accessed via parameter name `c`:

```csharp
// Comparison operators
"c.Price > 100"                    // Greater than
"c.Price >= 100"                   // Greater than or equal
"c.Price < 100"                    // Less than
"c.Price <= 100"                   // Less than or equal
"c.Name == \"Widget\""            // Equal (string)
"c.IsActive == true"               // Equal (boolean)
"c.Id == Guid.Parse(\"...\")"      // Equal (Guid)

// Logical operators
"c.Price > 100 && c.IsActive"      // AND
"c.Price > 100 || c.Price < 10"    // OR
"!c.IsActive"                       // NOT

// String methods
"c.Name.Contains(\"widget\")"       // Contains
"c.Code.StartsWith(\"PRD-\")"       // Starts with
"c.Code.EndsWith(\"-001\")"         // Ends with
"c.Name.ToLower() == \"widget\""    // Lower case

// Null handling
"c.Description != null"             // Not null
"c.Description == null"             // Is null

// Complex expressions
"(c.Price > 100 || c.IsFeatured) && c.IsActive"
"c.CategoryId == Guid.Parse(\"...\") && c.Price > 50"
```

**Registration:**

```csharp
// Register interpreter factory
builder.Services.AddScoped<IExpressionInterpreterFactory, ExpressionInterpreterFactory>();

// Register parser
builder.Services.AddScoped<IDynamicParser, DynamicParser>();
```

**Usage in API:**

```csharp
[HttpGet]
public async Task<IActionResult> GetProducts(
    [FromQuery] string? filter,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20)
{
    var products = await _productService.GetsAsync<ProductDTO>(
        expression: filter  // e.g., "c.Price > 100 && c.IsActive"
    );

    return Ok(products);
}
```

---

## Extension Methods

### ServiceCollectionExtensions

**Namespace:** `Sindika.AspNet.Common.Extensions`

Extension methods for DI registration.

```csharp
public static class ServiceCollectionExtensions
{
    // Register all Excel tools (validators, permissions, mappers)
    public static IServiceCollection AddExcelTools(
        this IServiceCollection services,
        Assembly? assembly = null);
}
```

**AddExcelTools:**

Auto-discovers and registers:

- All `IExcelValidator<T>` implementations
- All `IExcelPermission<T>` implementations
- All `IExcelMapper<TDto, TEntity>` implementations
- Factory classes for each

```csharp
// Register from calling assembly
builder.Services.AddExcelTools();

// Register from specific assembly
builder.Services.AddExcelTools(typeof(ProductExcelValidator).Assembly);
```

---

## Attributes

### NonTransactionalAttribute

**Namespace:** `Sindika.AspNet.Common.Attributes`

Marks interface methods as non-transactional (used with `WorkflowAwareServiceDecorator`).

```csharp
[AttributeUsage(AttributeTargets.Method)]
public sealed class NonTransactionalAttribute : Attribute { }
```

**Usage:**

```csharp
public interface IProductService
{
    // These methods run in transaction
    Task<Guid> CreateAsync(ProductParam param);
    Task<Guid> UpdateAsync(ProductParam param, Guid id);
    Task<Guid> DeleteAsync(Guid id);

    // These methods skip transaction (read-only)
    [NonTransactional]
    Task<ProductDTO> GetAsync(Guid id);

    [NonTransactional]
    Task<List<ProductDTO>> GetsAsync();

    [NonTransactional]
    Task<PaginationResponse<ProductPaginationDTO>> GetPaginationAsync(PaginationQuery query);
}
```

When using `WorkflowAwareServiceDecorator`, methods marked with `[NonTransactional]` will:

- Not participate in the current transaction
- Execute in isolated context via `ExecuteIsolatedAsync`
- Not trigger rollback if they fail
