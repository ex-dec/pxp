# API Quick Reference

Quick reference for all public APIs in Sindika.AspNet.Common v1.14.2.

## Interfaces

### Core Interfaces

| Interface                                                                | Namespace    | Description               |
| ------------------------------------------------------------------------ | ------------ | ------------------------- |
| `IBaseEntity`                                                            | `Interfaces` | Audit fields contract     |
| `IBaseService`                                                           | `Interfaces` | Service info contract     |
| `IBaseCrudService<TEntity, TEntityDTO, TPaginationDTO, TParam>`          | `Interfaces` | Full CRUD service         |
| `IGenericService<TContext, TEntity, TEntityDTO, TPaginationDTO, TParam>` | `Interfaces` | Open generic CRUD service |

### Repository Interfaces

| Interface                               | Namespace      | Description             |
| --------------------------------------- | -------------- | ----------------------- |
| `IBaseRepository<TEntity>`              | `Repositories` | Base repository         |
| `IGenericRepository<TContext, TEntity>` | `Repositories` | Open generic repository |

### Infrastructure Interfaces

| Interface               | Namespace    | Description            |
| ----------------------- | ------------ | ---------------------- |
| `IUnitOfWork<TContext>` | `Interfaces` | Transaction management |
| `ICacheService`         | `Interfaces` | Redis hash caching     |
| `IWorkflow<TContext>`   | `Interfaces` | Workflow execution     |
| `IUserContextAccessor`  | `Interfaces` | User context from JWT  |
| `IAsyncFunctionCache`   | `Interfaces` | In-memory async cache  |
| `IDynamicParser`        | `Parsers`    | Expression parsing     |

### Excel Interfaces

| Interface                       | Namespace       | Description            |
| ------------------------------- | --------------- | ---------------------- |
| `IExcelTemplate`                | `ExcelTemplate` | Template generation    |
| `IExcelValidator<TDto>`         | `Interfaces`    | Row validation         |
| `IExcelPermission<TEntity>`     | `Interfaces`    | Permission check       |
| `IExcelMapper<TDto, TEntity>`   | `Interfaces`    | DTO to entity mapping  |
| `IExcelTemplateWorkflowService` | `Interfaces`    | Workflow orchestration |
| `IExcelValidatorFactory`        | `Interfaces`    | Validator factory      |
| `IExcelPermissionFactory`       | `Interfaces`    | Permission factory     |
| `IExcelMapperFactory`           | `Interfaces`    | Mapper factory         |

---

## Classes

### Base Services

| Class                                                                                     | Namespace  | Description                |
| ----------------------------------------------------------------------------------------- | ---------- | -------------------------- |
| `BaseService`                                                                             | `Services` | Configuration + logging    |
| `BaseAppService<T, TContext>`                                                             | `Services` | + UoW + operation tracking |
| `BaseCrudService<T, TContext, TIRepository, TEntity, TEntityDTO, TPaginationDTO, TParam>` | `Services` | Full CRUD                  |
| `BaseCrudTransactionService<...>`                                                         | `Services` | Transaction-focused CRUD   |
| `GenericService<TContext, TEntity, TEntityDTO, TPaginationDTO, TParam>`                   | `Services` | Open generic CRUD          |

### Infrastructure Services

| Class                    | Namespace  | Description          |
| ------------------------ | ---------- | -------------------- |
| `UnitOfWork<TContext>`   | `Services` | EF Core transactions |
| `CacheService<TContext>` | `Services` | Redis hash cache     |
| `Workflow<TContext>`     | `Services` | Workflow wrapper     |
| `UserContextAccessor`    | `Services` | JWT claim extraction |
| `AsyncFunctionCache`     | `Services` | In-memory TTL cache  |
| `DynamicParser`          | `Parsers`  | Expression parsing   |

### Repositories

| Class                                  | Namespace      | Description              |
| -------------------------------------- | -------------- | ------------------------ |
| `BaseRepository<TEntity, TContext>`    | `Repositories` | Abstract base repository |
| `GenericRepository<TContext, TEntity>` | `Repositories` | Open generic repository  |

### Decorators

| Class                                        | Namespace    | Description           |
| -------------------------------------------- | ------------ | --------------------- |
| `WorkflowAwareServiceDecorator<T, TContext>` | `Decorators` | Transaction decorator |

### Models

| Class               | Namespace | Description        |
| ------------------- | --------- | ------------------ |
| `UserContext`       | `Models`  | User info from JWT |
| `TransactionOption` | `Models`  | Transaction config |

### Excel Classes

| Class                                     | Namespace       | Description     |
| ----------------------------------------- | --------------- | --------------- |
| `ImportPreviewResult<TTemplate, TEntity>` | `ExcelTemplate` | Preview result  |
| `ImportSubmitResult<TTemplate, TEntity>`  | `ExcelTemplate` | Submit result   |
| `ImportSummary`                           | `ExcelTemplate` | Import summary  |
| `ImportRowResult<TTemplate, TEntity>`     | `ExcelTemplate` | Row result      |
| `ImportCellResult`                        | `ExcelTemplate` | Cell result     |
| `ImportSubmitError`                       | `ExcelTemplate` | Submit error    |
| `PermissionInfo<TEntity>`                 | `ExcelTemplate` | Permission info |
| `ReferenceSheet`                          | `ExcelTemplate` | Reference sheet |

---

## Attributes

| Attribute                   | Namespace       | Target   | Description      |
| --------------------------- | --------------- | -------- | ---------------- |
| `ExcelMetadataAttribute`    | `ExcelTemplate` | Class    | Sheet metadata   |
| `ExcelColumnAttribute`      | `ExcelTemplate` | Property | Column config    |
| `NonTransactionalAttribute` | `Attributes`    | Method   | Skip transaction |

---

## Key Methods

### IBaseCrudService / IGenericService

```csharp
Task<Guid> CreateAsync(TParam param)
Task<Guid> UpdateAsync(TParam param, Guid id)
Task<Guid> DeleteAsync(Guid id)
Task<TEntityDTO> GetAsync(Guid id, Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null)
Task<PaginationResponse<TPaginationDTO>> GetPaginationAsync(PaginationQuery query, Func<...>? include = null)
Task<List<TResult>> GetsAsync<TResult>(Func<...>? include = null, List<Guid>? ids = null, string? expression = null)
Task<bool> IsExistAsync(Guid id)
Task<bool> IsExistContainsAsync(List<Guid> ids)
Task<TResult?> GetByPredicateAsync<TResult>(Expression<Func<TEntity, bool>> predicate, Func<...>? include = null)
Task<TResult?> GetByExpressionAsync<TResult>(string expression, Func<...>? include = null)
Task<long> LongCountAsync(Func<...>? include = null, string? expression = null)
Task<long> SumAsync(Expression<Func<TEntity, long>> selector, Func<...>? include = null, string? expression = null)
```

### IUnitOfWork

```csharp
Task ExecuteAsync(Func<Task> action)
Task ExecuteIsolatedAsync(Func<Task> action)
Task TryExecuteIsolatedAsync(Func<Task> action)
Task BeginTransactionAsync()
Task CommitAsync()
Task RollbackAsync()
void AddRollbackAction(Func<Task> rollbackAction)
TContext GetContext()
```

### IBaseRepository / IGenericRepository

```csharp
Task<Guid> CreateAsync(TEntity entity)
Task<Guid> UpdateAsync(TEntity entity)
Task<List<Guid>> CreateRangeAsync(List<TEntity> entities)
Task<List<Guid>> UpdateRangeAsync(List<TEntity> entities)
Task<TEntity?> GetAsync(Guid id)
Task<TResult?> GetAsync<TResult>(Guid id, Func<...>? include = null)
Task<List<TEntity>> GetsAsync(List<Guid>? ids = null)
Task<List<TResult>> GetsAsync<TResult>(Func<...>? include = null, List<Guid>? ids = null, Expression<...>? expr = null)
Task<ItemCountResponse<TResult>> GetPaginationAsync<TResult>(PaginationQuery query, Func<...>? include = null, Expression<...>? expr = null)
Task<TEntity?> GetByIdentifiersAsync(Dictionary<string, object> identifiers)
Task<TResult?> GetByPredicateAsync<TResult>(Expression<...> predicate, Func<...>? include = null)
Task<bool> IsExistAsync(Guid id)
Task<bool> IsExistContainsAsync(List<Guid> ids)
Task<long> LongCountAsync(Func<...>? include = null, Expression<...>? expr = null)
Task<long> SumAsync(Expression<...> selector, Func<...>? include = null, Expression<...>? expr = null)
```

### ICacheService

```csharp
Task HashSetAsync(string key, string field, string value, TimeSpan? expiration = null)
Task HashSetBatchAsync(string key, Dictionary<string, string> data, TimeSpan? expiration = null)
Task HashRemoveAsync(string key, string field)
Task<bool> IsExistHashAsync(string key, string field)
```

### IDynamicParser

```csharp
Expression<Func<T, bool>> ParseAsExpression<T>(string expressionText)
```

### IUserContextAccessor

```csharp
UserContext Current { get; }
void SetPage(string page)
void SetEvent(string evnt)
```

### IAsyncFunctionCache

```csharp
T GetOrAdd<T>(string key, Func<Task<T>> factory, TimeSpan? ttl = null) where T : notnull
```

### IWorkflow

```csharp
Task ExecuteAsync(Func<Task> action)
Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> action)
```

---

## DI Registration Examples

```csharp
// Core Infrastructure
builder.Services.AddScoped<TransactionOption>();
builder.Services.AddScoped<IUnitOfWork<AppDbContext>, UnitOfWork<AppDbContext>>();
builder.Services.AddScoped<ICacheService, CacheService<AppDbContext>>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddScoped<IAsyncFunctionCache, AsyncFunctionCache>();
builder.Services.AddScoped<IWorkflow<AppDbContext>, Workflow<AppDbContext>>();

// Expression Parsing
builder.Services.AddScoped<IExpressionInterpreterFactory, ExpressionInterpreterFactory>();
builder.Services.AddScoped<IDynamicParser, DynamicParser>();

// Open Generic Repository & Service
builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
builder.Services.AddScoped(typeof(IGenericService<,,,,>), typeof(GenericService<,,,,>));

// Custom Repository & Service
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();

// Excel Tools (auto-discovery)
builder.Services.AddExcelTools();
```

---

## Expression Syntax (DynamicParser)

```csharp
// Basic
"c.Price > 100"
"c.Name == \"Widget\""
"c.IsActive == true"

// Logical
"c.Price > 100 && c.IsActive"
"c.Price < 10 || c.IsFeatured"
"!c.IsDeleted"

// String
"c.Name.Contains(\"widget\")"
"c.Code.StartsWith(\"PRD-\")"

// Null
"c.Description != null"

// Guid
"c.CategoryId == Guid.Parse(\"00000000-0000-0000-0000-000000000000\")"
```
