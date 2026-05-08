# Interfaces Reference

This document provides comprehensive documentation for all interfaces in the Sindika.AspNet.Common library.

## Table of Contents

- [Core Interfaces](#core-interfaces)
  - [IBaseEntity](#ibaseentity)
  - [IBaseService](#ibaseservice)
  - [IBaseCrudService](#ibasecrudservice)
  - [IGenericService](#igenericservice)
- [Repository Interfaces](#repository-interfaces)
  - [IBaseRepository](#ibaserepository)
  - [IGenericRepository](#igenericrepository)
- [Infrastructure Interfaces](#infrastructure-interfaces)
  - [IUnitOfWork](#iunitofwork)
  - [ICacheService](#icacheservice)
  - [IWorkflow](#iworkflow)
  - [IUserContextAccessor](#iusercontextaccessor)
  - [IAsyncFunctionCache](#iasyncfunctioncache)
  - [IDynamicParser](#idynamicparser)
- [Excel Interfaces](#excel-interfaces)

---

## Core Interfaces

### IBaseEntity

**Namespace:** `Sindika.AspNet.Common.Interfaces`

Defines standard audit fields for all entity classes.

```csharp
public interface IBaseEntity
{
    Guid Id { get; set; }
    bool IsActive { get; set; }
    DateTimeOffset CreatedDate { get; set; }
    DateTimeOffset? UpdatedDate { get; set; }
    DateTimeOffset? DeletedDate { get; set; }
    string? CreatedBy { get; set; }
    string? UpdatedBy { get; set; }
    string? DeletedBy { get; set; }
}
```

**Properties:**

| Property      | Type              | Description                        |
| ------------- | ----------------- | ---------------------------------- |
| `Id`          | `Guid`            | Primary key identifier             |
| `IsActive`    | `bool`            | Soft delete flag (false = deleted) |
| `CreatedDate` | `DateTimeOffset`  | Record creation timestamp          |
| `UpdatedDate` | `DateTimeOffset?` | Last update timestamp              |
| `DeletedDate` | `DateTimeOffset?` | Soft delete timestamp              |
| `CreatedBy`   | `string?`         | Creator user identifier            |
| `UpdatedBy`   | `string?`         | Last updater identifier            |
| `DeletedBy`   | `string?`         | User who deleted the record        |

---

### IBaseService

**Namespace:** `Sindika.AspNet.Common.Interfaces`

Minimal service interface for operation metadata.

```csharp
public interface IBaseService
{
    InfoResponse GetInfo();
}
```

---

### IBaseCrudService

**Namespace:** `Sindika.AspNet.Common.Interfaces`

Comprehensive CRUD service interface with dynamic expression filtering.

```csharp
public interface IBaseCrudService<TEntity, TEntityDTO, TPaginationDTO, TParam> : IBaseService
{
    Task<Guid> CreateAsync(TParam param);
    Task<Guid> UpdateAsync(TParam param, Guid id);
    Task<Guid> DeleteAsync(Guid id);
    Task<PaginationResponse<TPaginationDTO>> GetPaginationAsync(
        PaginationQuery paginationQuery,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null);
    Task<TEntityDTO> GetAsync(Guid id, Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null);
    Task<List<TResult>> GetsAsync<TResult>(
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null,
        List<Guid>? ids = null,
        string? expression = null);
    Task<bool> IsExistAsync(Guid id);
    Task<bool> IsExistContainsAsync(List<Guid> ids);
    Task<TResult?> GetByPredicateAsync<TResult>(
        Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<TResult?> GetByExpressionAsync<TResult>(
        string expression,
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<long> LongCountAsync(
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
        string? expression = null);
    Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
        string? expression = null);
}
```

**Type Parameters:**

| Parameter        | Constraint | Description                      |
| ---------------- | ---------- | -------------------------------- |
| `TEntity`        | -          | Entity type                      |
| `TEntityDTO`     | -          | DTO for single entity response   |
| `TPaginationDTO` | -          | DTO for paginated list items     |
| `TParam`         | -          | Parameter type for create/update |

**New Methods in v1.14:**

| Method                 | Description                               |
| ---------------------- | ----------------------------------------- |
| `GetByExpressionAsync` | Query by dynamic string expression        |
| `LongCountAsync`       | Get count with optional expression filter |
| `SumAsync`             | Get sum with optional expression filter   |

**Usage Example:**

```csharp
// Query with dynamic expression
var products = await _productService.GetsAsync<ProductDTO>(
    include: q => q.Include(p => p.Category),
    expression: "c.Price > 100 && c.IsActive == true"
);

// Count with expression
var count = await _productService.LongCountAsync(
    expression: "c.CategoryId == Guid.Parse(\"...\")"
);

// Sum with expression
var totalValue = await _productService.SumAsync(
    selector: p => p.Price,
    expression: "c.IsActive == true"
);
```

---

### IGenericService

**Namespace:** `Sindika.AspNet.Common.Interfaces`

Full CRUD service interface with DbContext type parameter.

```csharp
public interface IGenericService<TContext, TEntity, TEntityDTO, TPaginationDTO, TParam> : IBaseService
    where TContext : DbContext
    where TEntity : class, IBaseEntity
    where TEntityDTO : class
    where TPaginationDTO : class
    where TParam : class
{
    Task<Guid> CreateAsync(TParam param);
    Task<Guid> UpdateAsync(TParam param, Guid id);
    Task<Guid> DeleteAsync(Guid id);
    Task<PaginationResponse<TPaginationDTO>> GetPaginationAsync(
        PaginationQuery paginationQuery,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null);
    Task<TEntityDTO> GetAsync(Guid id, Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null);
    Task<List<TResult>> GetsAsync<TResult>(
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null,
        List<Guid>? ids = null,
        string? expression = null);
    Task<bool> IsExistAsync(Guid id);
    Task<bool> IsExistContainsAsync(List<Guid> ids);
    Task<TResult?> GetByPredicateAsync<TResult>(
        Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<TResult?> GetByExpressionAsync<TResult>(
        string expression,
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<long> LongCountAsync(
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
        string? expression = null);
    Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
        string? expression = null);
}
```

---

## Repository Interfaces

### IBaseRepository

**Namespace:** `Sindika.AspNet.Common.Repositories`

Repository interface for entities, used with custom repositories.

```csharp
public interface IBaseRepository<TEntity>
{
    Task<Guid> CreateAsync(TEntity entity);
    Task<Guid> UpdateAsync(TEntity entity);
    Task<TResult?> GetAsync<TResult>(Guid id, Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<TEntity?> GetAsync(Guid id);
    Task<bool> IsExistAsync(Guid id);
    Task<ItemCountResponse<TResult>> GetPaginationAsync<TResult>(
        PaginationQuery paginationQuery,
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null,
        Expression<Func<TEntity, bool>>? expr = null);
    Task<ItemCountResponse<TEntity>> GetPaginationAsync(PaginationQuery paginationQuery);
    Task<TResult?> GetByIdentifiersAsync<TResult>(
        Dictionary<string, object> identifiers,
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<TEntity?> GetByIdentifiersAsync(Dictionary<string, object> identifiers);
    Task<bool> IsExistContainsAsync(List<Guid> ids);
    Task<List<TResult>> GetsAsync<TResult>(
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null,
        List<Guid>? ids = null,
        Expression<Func<TEntity, bool>>? expr = null);
    Task<List<TEntity>> GetsAsync(List<Guid>? ids = null);
    Task<List<Guid>> CreateRangeAsync(List<TEntity> entities);
    Task<List<Guid>> UpdateRangeAsync(List<TEntity> entities);
    Task<TResult?> GetByPredicateAsync<TResult>(
        Expression<Func<TEntity, bool>> predicate,
        Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<long> LongCountAsync(
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
        Expression<Func<TEntity, bool>>? expr = null);
    Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
        Expression<Func<TEntity, bool>>? expr = null);
}
```

---

### IGenericRepository

**Namespace:** `Sindika.AspNet.Common.Repositories`

Generic repository interface with DbContext type parameter.

```csharp
public interface IGenericRepository<TContext, TEntity>
    where TContext : DbContext
    where TEntity : class
{
    // Same methods as IBaseRepository
    Task<Guid> CreateAsync(TEntity entity);
    Task<Guid> UpdateAsync(TEntity entity);
    Task<TResult?> GetAsync<TResult>(Guid id, Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<TEntity?> GetAsync(Guid id);
    // ... (all other methods)
    Task<long> LongCountAsync(
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
        Expression<Func<TEntity, bool>>? expr = null);
    Task<long> SumAsync(
        Expression<Func<TEntity, long>> selector,
        Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
        Expression<Func<TEntity, bool>>? expr = null);
}
```

---

## Infrastructure Interfaces

### IUnitOfWork

**Namespace:** `Sindika.AspNet.Common.Interfaces`

Transaction management with workflow execution support.

```csharp
public interface IUnitOfWork<TContext> where TContext : DbContext
{
    Task ExecuteAsync(Func<Task> action);
    Task ExecuteIsolatedAsync(Func<Task> action);
    Task TryExecuteIsolatedAsync(Func<Task> action);
    Task BeginTransactionAsync();
    Task CommitAsync();
    Task RollbackAsync();
    void AddRollbackAction(Func<Task> rollbackAction);
    TContext GetContext();
}
```

**Methods:**

| Method                    | Description                                                         |
| ------------------------- | ------------------------------------------------------------------- |
| `ExecuteAsync`            | Executes action within transaction (reuses existing or creates new) |
| `ExecuteIsolatedAsync`    | Executes action in isolated transaction (always new context)        |
| `TryExecuteIsolatedAsync` | Same as ExecuteIsolatedAsync but swallows exceptions                |
| `BeginTransactionAsync`   | Begin a new transaction (respects TransactionOption)                |
| `CommitAsync`             | Commit the current transaction                                      |
| `RollbackAsync`           | Rollback the current transaction                                    |
| `AddRollbackAction`       | Add custom rollback action (for external resources like cache)      |
| `GetContext`              | Get the underlying DbContext                                        |

**Usage Example:**

```csharp
// Using ExecuteAsync for automatic transaction management
await _unitOfWork.ExecuteAsync(async () =>
{
    await _repository.CreateAsync(entity1);
    await _repository.CreateAsync(entity2);
    // Both operations in same transaction
});

// Manual transaction control
await _unitOfWork.BeginTransactionAsync();
try
{
    await _repository.CreateAsync(entity);
    await _cacheService.HashSetAsync("key", "field", "value");
    _unitOfWork.AddRollbackAction(async () =>
        await _cacheService.HashRemoveAsync("key", "field"));
    await _unitOfWork.CommitAsync();
}
catch
{
    await _unitOfWork.RollbackAsync();
    throw;
}
```

---

### ICacheService

**Namespace:** `Sindika.AspNet.Common.Interfaces`

Redis hash-based caching interface.

```csharp
public interface ICacheService
{
    Task HashSetAsync(string key, string field, string value, TimeSpan? expiration = null);
    Task HashSetBatchAsync(string key, Dictionary<string, string> accessData, TimeSpan? expiration = null);
    Task HashRemoveAsync(string key, string field);
    Task<bool> IsExistHashAsync(string key, string field);
}
```

---

### IWorkflow

**Namespace:** `Sindika.AspNet.Common.Interfaces`

Workflow execution wrapper for transactional operations.

```csharp
public interface IWorkflow<TContext>
{
    Task ExecuteAsync(Func<Task> action);
    Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> action);
}
```

**Usage Example:**

```csharp
// Execute multiple operations in a workflow
await _workflow.ExecuteAsync(async () =>
{
    await _productService.CreateAsync(productParam);
    await _inventoryService.CreateAsync(inventoryParam);
});

// Execute with result
var result = await _workflow.ExecuteAsync(async () =>
{
    return await _productService.CreateAsync(productParam);
});
```

---

### IUserContextAccessor

**Namespace:** `Sindika.AspNet.Common.Interfaces`

User context accessor from JWT claims and HTTP headers.

```csharp
public interface IUserContextAccessor
{
    UserContext Current { get; }
    void SetPage(string page);
    void SetEvent(string evnt);
}
```

**UserContext Properties:**

| Property     | Type                  | Description                                                 |
| ------------ | --------------------- | ----------------------------------------------------------- |
| `Id`         | `string`              | User ID from `user_id` claim                                |
| `Name`       | `string`              | User name from `name` claim                                 |
| `Email`      | `string`              | Email from `email` claim                                    |
| `FirstName`  | `string`              | First name from `given_name` claim                          |
| `LastName`   | `string`              | Last name from `surname` claim                              |
| `Roles`      | `IEnumerable<string>` | All roles from `role` claims                                |
| `RoleActive` | `string`              | Active role from `X-Role-Active` header or first role claim |
| `IsSuper`    | `bool`                | Is super admin from `is_super` claim                        |
| `Page`       | `string`              | Current page (set manually)                                 |
| `Event`      | `string`              | Current event (set manually)                                |

---

### IAsyncFunctionCache

**Namespace:** `Sindika.AspNet.Common.Interfaces`

In-memory async function cache with TTL support.

```csharp
public interface IAsyncFunctionCache
{
    T GetOrAdd<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan? ttl = null
    ) where T : notnull;
}
```

**Usage Example:**

```csharp
// Cache expensive database query
var categories = _cache.GetOrAdd(
    key: "all-categories",
    factory: async () => await _categoryRepository.GetsAsync(),
    ttl: TimeSpan.FromMinutes(10)
);
```

---

### IDynamicParser

**Namespace:** `Sindika.AspNet.Common.Parsers`

Dynamic expression parser using DynamicExpresso.

```csharp
public interface IDynamicParser
{
    Expression<Func<T, bool>> ParseAsExpression<T>(string expressionText);
}
```

**Usage Example:**

```csharp
// Parse string expression to LINQ expression
var expression = _parser.ParseAsExpression<Product>("c.Price > 100 && c.IsActive == true");
var products = await _repository.GetsAsync<Product>(expr: expression);
```

---

## Excel Interfaces

### IExcelTemplate

Generate Excel templates with existing data.

```csharp
public interface IExcelTemplate
{
    byte[] GenerateTemplate<TDto, TEntity>(
        IEnumerable<TEntity>? existingData = null,
        string? author = null,
        IEnumerable<ReferenceSheet>? referenceSheets = null);
}
```

### IExcelValidator

Validate import data.

```csharp
public interface IExcelValidator<TDto>
{
    Task<List<string>> ValidateAsync(TDto dto);
}
```

### IExcelPermission

Check import permissions.

```csharp
public interface IExcelPermission<TEntity>
{
    Task<IDictionary<string, PermissionInfo<TEntity>>> PermissionAsync();
}
```

### IExcelMapper

Map DTO to entity.

```csharp
public interface IExcelMapper<TDto, TEntity>
{
    Task<TEntity> MapAsync(TDto dto, TEntity? existing);
}
```

### IExcelTemplateWorkflowService

Orchestrates Excel import/export workflow.

```csharp
public interface IExcelTemplateWorkflowService
{
    Task<byte[]> GenerateTemplateAsync<TTemplate, TEntity>(
        Func<Task<IEnumerable<TEntity>>> dataFunc,
        string? author = null,
        IEnumerable<ReferenceSheet>? referenceSheets = null);

    Task<ImportPreviewResult<TTemplate, TEntity>> PreviewImportAsync<TTemplate, TEntity>(
        Stream excelStream,
        string filePath,
        IEnumerable<IExcelValidator<TTemplate>> validators,
        IExcelPermission<TEntity> permission)
        where TTemplate : class, new()
        where TEntity : class, new();

    Task<ImportSubmitResult<TTemplate, TEntity>> SubmitImportAsync<TTemplate, TEntity, TContext>(
        ImportPreviewResult<TTemplate, TEntity> preview,
        IExcelMapper<TTemplate, TEntity> mapper,
        int batchSize = 200,
        Func<List<(TTemplate Dto, TEntity Entity)>, TContext, Task>? afterInsertAsync = null,
        Func<List<(TTemplate Dto, TEntity Entity)>, TContext, Task>? afterUpdateAsync = null,
        CancellationToken cancellationToken = default)
        where TTemplate : class, new()
        where TContext : DbContext
        where TEntity : class, new();
}
```

### Factory Interfaces

```csharp
public interface IExcelValidatorFactory
{
    IExcelValidator<TDto> Create<TDto>();
}

public interface IExcelPermissionFactory
{
    IExcelPermission<TEntity> Create<TEntity>();
}

public interface IExcelMapperFactory
{
    IExcelMapper<TDto, TEntity> Create<TDto, TEntity>();
}
```
