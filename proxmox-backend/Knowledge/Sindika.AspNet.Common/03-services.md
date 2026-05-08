# Services Reference

This document provides comprehensive documentation for all service implementations in the Sindika.AspNet.Common library.

## Table of Contents

- [Base Services](#base-services)
  - [BaseService](#baseservice)
  - [BaseAppService](#baseappservice)
- [CRUD Services](#crud-services)
  - [BaseCrudService](#basecrudservice)
  - [BaseCrudTransactionService](#basecrudtransactionservice)
  - [GenericService](#genericservice)
- [Infrastructure Services](#infrastructure-services)
  - [UnitOfWork](#unitofwork)
  - [CacheService](#cacheservice)
  - [Workflow](#workflow)
  - [UserContextAccessor](#usercontextaccessor)
  - [AsyncFunctionCache](#asyncfunctioncache)
  - [DynamicParser](#dynamicparser)
- [Decorators](#decorators)
  - [WorkflowAwareServiceDecorator](#workflowawareservicedecorator)

---

## Base Services

### BaseService

**Namespace:** `Sindika.AspNet.Common.Services`

Abstract base class providing configuration and logging.

```csharp
public abstract class BaseService
{
    protected readonly IConfiguration _configuration;
    protected readonly ILogger _logger;

    protected BaseService(IConfiguration configuration, ILogger logger)
    {
        _configuration = configuration;
        _logger = logger;
    }
}
```

---

### BaseAppService

**Namespace:** `Sindika.AspNet.Common.Services`

Extends `BaseService` with operation tracking and Unit of Work.

```csharp
public abstract class BaseAppService<T, TContext> : BaseService, IBaseService
    where TContext : DbContext
{
    protected readonly IUnitOfWork<TContext> _unitOfWork;
    protected InfoResponse _infoResponse;

    public BaseAppService(
        IConfiguration configuration,
        ILogger<T> logger,
        IUnitOfWork<TContext> unitOfWork)
        : base(configuration, logger)
    {
        _unitOfWork = unitOfWork;
        _infoResponse = new InfoResponse { Records = new List<string>() };
    }

    protected void StartOperation(string operation);
    protected void EndOperation();
    protected void AppendRecords(string? recordId, List<string>? recordIds = null);
    public InfoResponse GetInfo();
}
```

**Operation Tracking Methods:**

| Method                             | Description                                                       |
| ---------------------------------- | ----------------------------------------------------------------- |
| `StartOperation(string operation)` | Starts tracking with operation name (INSERT, UPDATE, DELETE, GET) |
| `EndOperation()`                   | Ends tracking and calculates execution time                       |
| `AppendRecords(...)`               | Adds processed record IDs to the response                         |
| `GetInfo()`                        | Returns the operation metadata                                    |

**InfoResponse Structure:**

```csharp
public class InfoResponse
{
    public string Module { get; set; }      // Service name
    public string Operation { get; set; }    // Operation type
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset EndTime { get; set; }
    public long ExecutionTime { get; set; }  // Milliseconds
    public List<string> Records { get; set; } // Affected record IDs
}
```

---

## CRUD Services

### BaseCrudService

**Namespace:** `Sindika.AspNet.Common.Services`

Full CRUD implementation with custom repository, user context, and dynamic expression parsing.

```csharp
public class BaseCrudService<T, TContext, TIRepository, TEntity, TEntityDTO, TPaginationDTO, TParam>
    : BaseAppService<T, TContext>, IBaseCrudService<TEntity, TEntityDTO, TPaginationDTO, TParam>
    where TContext : DbContext
    where TIRepository : IBaseRepository<TEntity>
    where TEntity : class, IBaseEntity
    where TEntityDTO : class
    where TPaginationDTO : PaginationBaseItem
    where TParam : class
{
    protected readonly TIRepository _repository;
    protected readonly IDynamicParser _parser;
    protected readonly IUserContextAccessor _userContext;

    public BaseCrudService(
        IConfiguration configuration,
        ILogger<T> logger,
        IUnitOfWork<TContext> unitOfWork,
        TIRepository repository,
        IUserContextAccessor userContext,
        IDynamicParser parser)
        : base(configuration, logger, unitOfWork)
    {
        _repository = repository;
        _parser = parser;
        _userContext = userContext;
    }
}
```

**CRUD Methods:**

All methods automatically:

- Track operations via `StartOperation`/`EndOperation`
- Set audit fields (`CreatedBy`, `UpdatedBy`, `DeletedBy`)
- Use `IUserContextAccessor` for user name
- Support dynamic expression filtering

**Usage Example:**

```csharp
public interface IProductService : IBaseCrudService<Product, ProductDTO, ProductPaginationDTO, ProductParam> { }

public class ProductService : BaseCrudService<
    ProductService,
    AppDbContext,
    IProductRepository,
    Product,
    ProductDTO,
    ProductPaginationDTO,
    ProductParam>, IProductService
{
    public ProductService(
        IConfiguration configuration,
        ILogger<ProductService> logger,
        IUnitOfWork<AppDbContext> unitOfWork,
        IProductRepository repository,
        IUserContextAccessor userContext,
        IDynamicParser parser)
        : base(configuration, logger, unitOfWork, repository, userContext, parser)
    {
    }

    // Override methods as needed
    public override async Task<Guid> CreateAsync(ProductParam param)
    {
        // Custom validation
        if (string.IsNullOrEmpty(param.Name))
            throw new BadRequestException("Product name is required");

        return await base.CreateAsync(param);
    }
}
```

---

### BaseCrudTransactionService

**Namespace:** `Sindika.AspNet.Common.Services`

Similar to `BaseCrudService` but designed for scenarios with explicit transaction control.

```csharp
public class BaseCrudTransactionService<T, TContext, TIRepository, TEntity, TEntityDTO, TPaginationDTO, TParam>
    : BaseAppService<T, TContext>, IBaseCrudService<TEntity, TEntityDTO, TPaginationDTO, TParam>
    where TContext : DbContext
    where TIRepository : IBaseRepository<TEntity>
    where TEntity : class, IBaseEntity
    // ... same constraints as BaseCrudService
{
    // Same implementation but for different transaction patterns
}
```

---

### GenericService

**Namespace:** `Sindika.AspNet.Common.Services`

Open generic CRUD service using `IGenericRepository` - no custom repository needed.

```csharp
public class GenericService<TContext, TEntity, TEntityDTO, TPaginationDTO, TParam>
    : BaseAppService<BaseService, TContext>, IGenericService<TContext, TEntity, TEntityDTO, TPaginationDTO, TParam>
    where TContext : DbContext
    where TParam : class
    where TEntityDTO : class
    where TEntity : class, IBaseEntity
    where TPaginationDTO : PaginationBaseItem
{
    protected readonly IGenericRepository<TContext, TEntity> _repository;
    private readonly IDynamicParser _parser;
    private readonly IUserContextAccessor _userContext;
}
```

**Differences from BaseCrudService:**

| Feature       | GenericService                               | BaseCrudService                       |
| ------------- | -------------------------------------------- | ------------------------------------- |
| Repository    | Uses `IGenericRepository<TContext, TEntity>` | Uses custom `TIRepository`            |
| Registration  | Can be registered as open generic            | Must create concrete service class    |
| Customization | Limited (use for simple CRUD)                | Full customization (override methods) |

**Registration:**

```csharp
// Register as open generic - works for any entity
builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
builder.Services.AddScoped(typeof(IGenericService<,,,,>), typeof(GenericService<,,,,>));

// Usage in controller
public class ProductController : ControllerBase
{
    private readonly IGenericService<AppDbContext, Product, ProductDTO, ProductPaginationDTO, ProductParam> _service;
}
```

---

## Infrastructure Services

### UnitOfWork

**Namespace:** `Sindika.AspNet.Common.Services`

Manages EF Core transactions with support for nested transactions and rollback actions.

```csharp
public class UnitOfWork<TContext> : IUnitOfWork<TContext> where TContext : DbContext
{
    public UnitOfWork(
        IDbContextFactory<TContext> dbContextFactory,
        ILogger<UnitOfWork<TContext>> logger,
        TransactionOption transactionOption)
}
```

**Key Features:**

1. **Automatic Transaction Reuse:** `ExecuteAsync` reuses existing transaction or creates new one
2. **Isolated Execution:** `ExecuteIsolatedAsync` always creates new DbContext and transaction
3. **TransactionOption Support:** Can disable transactions via configuration
4. **Custom Rollback Actions:** Execute compensating actions on rollback

**Usage Examples:**

```csharp
// 1. Workflow-style execution (recommended)
await _unitOfWork.ExecuteAsync(async () =>
{
    await _productRepository.CreateAsync(product);
    await _inventoryRepository.CreateAsync(inventory);
    // Auto-commits on success, auto-rollbacks on exception
});

// 2. Nested transactions (inner reuses outer transaction)
await _unitOfWork.ExecuteAsync(async () =>
{
    await _productRepository.CreateAsync(product);

    // This reuses the outer transaction
    await _unitOfWork.ExecuteAsync(async () =>
    {
        await _inventoryRepository.CreateAsync(inventory);
    });
});

// 3. Isolated execution (for independent operations)
await _unitOfWork.ExecuteIsolatedAsync(async () =>
{
    // Uses separate DbContext and transaction
    await _auditService.LogAsync(auditEntry);
});

// 4. Manual transaction control
await _unitOfWork.BeginTransactionAsync();
try
{
    await _repository.CreateAsync(entity);

    // Add rollback action for external resources
    await _cacheService.HashSetAsync("key", "id", entity.Id.ToString());
    _unitOfWork.AddRollbackAction(async () =>
        await _cacheService.HashRemoveAsync("key", "id"));

    await _unitOfWork.CommitAsync();
}
catch
{
    await _unitOfWork.RollbackAsync(); // Also executes rollback actions
    throw;
}
```

---

### CacheService

**Namespace:** `Sindika.AspNet.Common.Services`

Redis hash-based caching with transaction-aware rollback support.

```csharp
public class CacheService<TContext> : ICacheService where TContext : DbContext
{
    public CacheService(
        IConnectionMultiplexer redisConnection,
        IUnitOfWork<TContext> unitOfWork)
}
```

**Methods:**

| Method              | Description                             |
| ------------------- | --------------------------------------- |
| `HashSetAsync`      | Set hash field with optional expiration |
| `HashSetBatchAsync` | Set multiple hash fields atomically     |
| `HashRemoveAsync`   | Remove hash field                       |
| `IsExistHashAsync`  | Check if hash field exists              |

**Usage with Rollback:**

```csharp
// CacheService automatically adds rollback actions
await _unitOfWork.BeginTransactionAsync();
try
{
    await _repository.CreateAsync(entity);
    await _cacheService.HashSetAsync("products", entity.Id.ToString(), jsonData);
    await _unitOfWork.CommitAsync();
}
catch
{
    await _unitOfWork.RollbackAsync(); // Cache entry is automatically removed
    throw;
}
```

---

### Workflow

**Namespace:** `Sindika.AspNet.Common.Services`

Wrapper for transactional workflow execution.

```csharp
public class Workflow<TContext> : IWorkflow<TContext> where TContext : DbContext
{
    public Workflow(IUnitOfWork<TContext> uow)

    public async Task ExecuteAsync(Func<Task> action)
    public async Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> action)
}
```

**Usage:**

```csharp
// Execute workflow with automatic transaction management
await _workflow.ExecuteAsync(async () =>
{
    await _orderService.CreateAsync(order);
    await _inventoryService.DeductAsync(order.Items);
    await _paymentService.ChargeAsync(order.Total);
});

// Execute with result
var orderId = await _workflow.ExecuteAsync(async () =>
{
    return await _orderService.CreateAsync(order);
});
```

---

### UserContextAccessor

**Namespace:** `Sindika.AspNet.Common.Services`

Extracts user context from JWT claims and HTTP headers.

```csharp
public class UserContextAccessor : IUserContextAccessor
{
    private const string ROLE_ACTIVE_HEADER = "X-Role-Active";

    public UserContextAccessor(IHttpContextAccessor httpContextAccessor)

    public UserContext Current { get; }
    public void SetPage(string page)
    public void SetEvent(string evnt)
}
```

**Claim Mappings:**

| Property     | Claim Type                           |
| ------------ | ------------------------------------ |
| `Id`         | `user_id`                            |
| `Name`       | `name`                               |
| `Email`      | `ClaimTypes.Email`                   |
| `FirstName`  | `ClaimTypes.GivenName`               |
| `LastName`   | `ClaimTypes.Surname`                 |
| `Roles`      | `ClaimTypes.Role` (all)              |
| `IsSuper`    | `is_super`                           |
| `RoleActive` | `X-Role-Active` header or first role |

**Usage:**

```csharp
public class ProductService : BaseCrudService<...>
{
    public override async Task<Guid> CreateAsync(ProductParam param)
    {
        // User info is automatically available
        var userName = _userContext.Current.Name;
        var userId = _userContext.Current.Id;
        var isAdmin = _userContext.Current.IsSuper;

        // Set page/event for auditing
        _userContext.SetPage("Products");
        _userContext.SetEvent("Create");

        return await base.CreateAsync(param);
    }
}
```

---

### AsyncFunctionCache

**Namespace:** `Sindika.AspNet.Common.Services`

In-memory async function cache with TTL support.

```csharp
public sealed class AsyncFunctionCache : IAsyncFunctionCache
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(5);

    public T GetOrAdd<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan? ttl = null
    ) where T : notnull
}
```

**Features:**

- Thread-safe using `ConcurrentDictionary`
- Lazy initialization for factory execution
- Automatic expiration handling
- Default 5-minute TTL

**Usage:**

```csharp
// Cache expensive query results
var categories = _cache.GetOrAdd(
    "all-active-categories",
    async () => await _categoryRepository.GetsAsync(),
    TimeSpan.FromMinutes(30)
);

// Cache configuration values
var settings = _cache.GetOrAdd(
    "app-settings",
    async () => await _settingsService.GetAllAsync(),
    TimeSpan.FromHours(1)
);
```

---

### DynamicParser

**Namespace:** `Sindika.AspNet.Common.Parsers`

Parses string expressions to LINQ Expression trees using DynamicExpresso.

```csharp
public class DynamicParser : IDynamicParser
{
    public DynamicParser(IExpressionInterpreterFactory factory)

    public Expression<Func<T, bool>> ParseAsExpression<T>(string expressionText)
}
```

**Expression Syntax:**

The parser uses DynamicExpresso syntax with the entity available as `c`:

```csharp
// Simple comparisons
"c.Price > 100"
"c.Name == \"Product A\""
"c.IsActive == true"

// Logical operators
"c.Price > 100 && c.IsActive == true"
"c.CategoryId == Guid.Parse(\"...\") || c.Price < 50"

// String methods
"c.Name.Contains(\"widget\")"
"c.Code.StartsWith(\"PRD-\")"

// Null checks
"c.Description != null"
```

**Usage:**

```csharp
// In service
var expression = _parser.ParseAsExpression<Product>("c.Price > 100");
var products = await _repository.GetsAsync<Product>(expr: expression);

// In API query
[HttpGet]
public async Task<IActionResult> GetProducts([FromQuery] string filter)
{
    var products = await _productService.GetsAsync<ProductDTO>(
        expression: filter // e.g., "c.Price > 100"
    );
    return Ok(products);
}
```

---

## Decorators

### WorkflowAwareServiceDecorator

**Namespace:** `Sindika.AspNet.Common.Decorators`

DispatchProxy-based decorator for automatic transaction management with `[NonTransactional]` attribute support.

```csharp
public class WorkflowAwareServiceDecorator<T, TContext> : DispatchProxy
    where TContext : DbContext
{
    public T Inner { get; set; }
    public IUnitOfWork<TContext> UnitOfWork { get; set; }
    public ILogger<WorkflowAwareServiceDecorator<T, TContext>> Logger { get; set; }
}
```

**Features:**

- Automatic transaction wrapping for all service methods
- `[NonTransactional]` attribute to skip transaction for specific methods
- Thread-safe method metadata caching
- Automatic cache cleanup after idle timeout

**NonTransactionalAttribute:**

```csharp
[AttributeUsage(AttributeTargets.Method)]
public sealed class NonTransactionalAttribute : Attribute { }
```

**Usage:**

```csharp
// 1. Define interface with NonTransactional methods
public interface IProductService
{
    Task<Guid> CreateAsync(ProductParam param);  // Transactional
    Task<Guid> UpdateAsync(ProductParam param, Guid id);  // Transactional

    [NonTransactional]
    Task<ProductDTO> GetAsync(Guid id);  // Non-transactional (read-only)

    [NonTransactional]
    Task<List<ProductDTO>> GetsAsync();  // Non-transactional (read-only)
}

// 2. Create decorated service using factory
public static class WorkflowDecoratorFactory
{
    public static TInterface Create<TInterface, TContext>(
        TInterface inner,
        IUnitOfWork<TContext> unitOfWork,
        ILoggerFactory loggerFactory)
        where TContext : DbContext
        where TInterface : class
}

// 3. Register in DI
builder.Services.AddScoped<IProductService>(sp =>
{
    var inner = sp.GetRequiredService<ProductService>();
    var uow = sp.GetRequiredService<IUnitOfWork<AppDbContext>>();
    var loggerFactory = sp.GetRequiredService<ILoggerFactory>();

    return WorkflowDecoratorFactory.Create<IProductService, AppDbContext>(
        inner, uow, loggerFactory);
});
```
