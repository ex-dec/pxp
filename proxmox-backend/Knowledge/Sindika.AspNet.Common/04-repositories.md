# Repositories Reference

This document provides comprehensive documentation for repository pattern implementations in the Sindika.AspNet.Common library.

## Table of Contents

- [Overview](#overview)
- [Repository Interfaces](#repository-interfaces)
- [Repository Implementations](#repository-implementations)
  - [BaseRepository](#baserepository)
  - [GenericRepository](#genericrepository)
- [Usage Patterns](#usage-patterns)
- [Query Building](#query-building)

---

## Overview

The library provides two repository patterns:

| Pattern                | Interface                               | Implementation                         | Use Case                                         |
| ---------------------- | --------------------------------------- | -------------------------------------- | ------------------------------------------------ |
| **Custom Repository**  | `IBaseRepository<TEntity>`              | `BaseRepository<TEntity, TContext>`    | Domain-specific repositories with custom methods |
| **Generic Repository** | `IGenericRepository<TContext, TEntity>` | `GenericRepository<TContext, TEntity>` | Simple CRUD without custom logic                 |

Both implementations:

- Extend `ExpressionBuilder` from `Sindika.AspNet.QueryBuilder`
- Use `IUnitOfWork` for DbContext access
- Auto-filter by `IsActive` (soft delete support)
- Include `TagWithCallSiteGlobal()` for query diagnostics

---

## Repository Interfaces

### IBaseRepository\<TEntity\>

**Namespace:** `Sindika.AspNet.Common.Repositories`

```csharp
public interface IBaseRepository<TEntity>
{
    // Create
    Task<Guid> CreateAsync(TEntity entity);
    Task<List<Guid>> CreateRangeAsync(List<TEntity> entities);

    // Update
    Task<Guid> UpdateAsync(TEntity entity);
    Task<List<Guid>> UpdateRangeAsync(List<TEntity> entities);

    // Read - Single
    Task<TEntity?> GetAsync(Guid id);
    Task<TResult?> GetAsync<TResult>(Guid id, Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<TEntity?> GetByIdentifiersAsync(Dictionary<string, object> identifiers);
    Task<TResult?> GetByIdentifiersAsync<TResult>(Dictionary<string, object> identifiers, Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);
    Task<TResult?> GetByPredicateAsync<TResult>(Expression<Func<TEntity, bool>> predicate, Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null);

    // Read - Multiple
    Task<List<TEntity>> GetsAsync(List<Guid>? ids = null);
    Task<List<TResult>> GetsAsync<TResult>(Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null, List<Guid>? ids = null, Expression<Func<TEntity, bool>>? expr = null);

    // Read - Pagination
    Task<ItemCountResponse<TEntity>> GetPaginationAsync(PaginationQuery paginationQuery);
    Task<ItemCountResponse<TResult>> GetPaginationAsync<TResult>(PaginationQuery paginationQuery, Func<IQueryable<TEntity>, IQueryable<TResult>>? include = null, Expression<Func<TEntity, bool>>? expr = null);

    // Existence Checks
    Task<bool> IsExistAsync(Guid id);
    Task<bool> IsExistContainsAsync(List<Guid> ids);

    // Aggregation
    Task<long> LongCountAsync(Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null, Expression<Func<TEntity, bool>>? expr = null);
    Task<long> SumAsync(Expression<Func<TEntity, long>> selector, Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null, Expression<Func<TEntity, bool>>? expr = null);
}
```

### IGenericRepository\<TContext, TEntity\>

**Namespace:** `Sindika.AspNet.Common.Repositories`

Same methods as `IBaseRepository` but with explicit `TContext` type parameter.

```csharp
public interface IGenericRepository<TContext, TEntity>
    where TContext : DbContext
    where TEntity : class
{
    // Same methods as IBaseRepository
}
```

---

## Repository Implementations

### BaseRepository

**Namespace:** `Sindika.AspNet.Common.Repositories`

Abstract base repository for creating domain-specific repositories.

```csharp
public abstract class BaseRepository<TEntity, TContext> : ExpressionBuilder, IBaseRepository<TEntity>
    where TEntity : class, IBaseEntity
    where TContext : DbContext
{
    protected readonly IUnitOfWork<TContext> _unitOfWork;
    protected readonly DbSet<TEntity> _dbSet;

    protected BaseRepository(IUnitOfWork<TContext> unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _dbSet = _unitOfWork.GetContext().Set<TEntity>();
    }
}
```

**Creating a Custom Repository:**

```csharp
// 1. Define interface with custom methods
public interface IProductRepository : IBaseRepository<Product>
{
    Task<Product?> GetBySkuAsync(string sku);
    Task<List<Product>> GetByCategoryAsync(Guid categoryId);
    Task<decimal> GetTotalValueAsync();
}

// 2. Implement the repository
public class ProductRepository : BaseRepository<Product, AppDbContext>, IProductRepository
{
    public ProductRepository(IUnitOfWork<AppDbContext> unitOfWork)
        : base(unitOfWork) { }

    public async Task<Product?> GetBySkuAsync(string sku)
    {
        return await _dbSet
            .Where(p => p.IsActive && p.Sku == sku)
            .TagWithCallSiteGlobal()
            .FirstOrDefaultAsync();
    }

    public async Task<List<Product>> GetByCategoryAsync(Guid categoryId)
    {
        return await _dbSet
            .Where(p => p.IsActive && p.CategoryId == categoryId)
            .Include(p => p.Category)
            .TagWithCallSiteGlobal()
            .ToListAsync();
    }

    public async Task<decimal> GetTotalValueAsync()
    {
        return await _dbSet
            .Where(p => p.IsActive)
            .TagWithCallSiteGlobal()
            .SumAsync(p => p.Price * p.Quantity);
    }
}

// 3. Register in DI
builder.Services.AddScoped<IProductRepository, ProductRepository>();
```

---

### GenericRepository

**Namespace:** `Sindika.AspNet.Common.Repositories`

Open generic repository for simple CRUD operations.

```csharp
public class GenericRepository<TContext, TEntity> : ExpressionBuilder, IGenericRepository<TContext, TEntity>
    where TContext : DbContext
    where TEntity : class, IBaseEntity
{
    protected readonly IUnitOfWork<TContext> _unitOfWork;
    protected readonly DbSet<TEntity> _dbSet;

    public GenericRepository(IUnitOfWork<TContext> unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _dbSet = _unitOfWork.GetContext().Set<TEntity>();
    }
}
```

**Registration:**

```csharp
// Register as open generic
builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));

// Usage - automatically resolves for any entity
public class CategoryController : ControllerBase
{
    private readonly IGenericRepository<AppDbContext, Category> _repository;

    public CategoryController(IGenericRepository<AppDbContext, Category> repository)
    {
        _repository = repository;
    }
}
```

---

## Usage Patterns

### Basic CRUD Operations

```csharp
// Create
var product = new Product { Name = "Widget", Price = 99.99m };
var id = await _repository.CreateAsync(product);

// Create Multiple
var products = new List<Product> { product1, product2, product3 };
var ids = await _repository.CreateRangeAsync(products);

// Update
product.Price = 89.99m;
await _repository.UpdateAsync(product);

// Get by ID
var product = await _repository.GetAsync(productId);

// Get with Include (projection)
var productWithCategory = await _repository.GetAsync<ProductWithCategoryDTO>(
    productId,
    q => q.Include(p => p.Category)
          .Select(p => new ProductWithCategoryDTO {
              Id = p.Id,
              Name = p.Name,
              CategoryName = p.Category.Name
          })
);

// Get all
var allProducts = await _repository.GetsAsync();

// Get by IDs
var someProducts = await _repository.GetsAsync(new List<Guid> { id1, id2, id3 });
```

### Filtering with Expressions

```csharp
// Using expression parameter
var expensiveProducts = await _repository.GetsAsync<ProductDTO>(
    include: q => q.Include(p => p.Category)
                   .Select(p => new ProductDTO { Id = p.Id, Name = p.Name }),
    expr: p => p.Price > 100
);

// Using predicate
var product = await _repository.GetByPredicateAsync<Product>(
    predicate: p => p.Sku == "SKU-001",
    include: q => q.Include(p => p.Category)
);

// Combining filters
var filteredProducts = await _repository.GetsAsync<Product>(
    include: q => q.Include(p => p.Category)
                   .Where(p => p.Category.IsActive),
    ids: specificIds,
    expr: p => p.Price > 50 && p.Price < 200
);
```

### Pagination

```csharp
// Simple pagination
var paginationQuery = new PaginationQuery
{
    Pagination = new Pagination { Page = 1, PageSize = 20 },
    Filters = new List<FilterItem>
    {
        new FilterItem { Field = "Name", Value = "Widget", Operator = "contains" }
    },
    Sorts = new List<SortItem>
    {
        new SortItem { Field = "Price", Direction = "desc" }
    }
};

var result = await _repository.GetPaginationAsync(paginationQuery);
// result.Items - List<Product>
// result.Count - Total count

// Pagination with projection and expression
var result = await _repository.GetPaginationAsync<ProductDTO>(
    paginationQuery,
    include: q => q.Include(p => p.Category)
                   .Select(p => new ProductDTO { ... }),
    expr: p => p.CategoryId == categoryId
);
```

### Aggregation

```csharp
// Count
var activeCount = await _repository.LongCountAsync();

// Count with filter
var expensiveCount = await _repository.LongCountAsync(
    expr: p => p.Price > 100
);

// Sum
var totalValue = await _repository.SumAsync(
    selector: p => (long)(p.Price * 100), // Convert to long for cents
    expr: p => p.IsActive
);
```

### Get by Identifiers

For composite keys or business keys:

```csharp
// Find by multiple fields
var identifiers = new Dictionary<string, object>
{
    { "Code", "PRD-001" },
    { "CategoryId", categoryId }
};

var product = await _repository.GetByIdentifiersAsync(identifiers);

// With projection
var productDto = await _repository.GetByIdentifiersAsync<ProductDTO>(
    identifiers,
    include: q => q.Select(p => new ProductDTO { ... })
);
```

---

## Query Building

The repositories extend `ExpressionBuilder` from `Sindika.AspNet.QueryBuilder`, providing:

### BuildDynamicFilter

Builds filter expression from `PaginationQuery.Filters`:

```csharp
// Inside repository
var filter = BuildDynamicFilter<ProductDTO>(paginationQuery);
query = query.Where(filter);
```

### BuildDynamicPredicate

Builds predicate from dictionary:

```csharp
// Inside repository
var predicate = BuildDynamicPredicate<Product>(identifiers);
query = query.Where(predicate);
```

### BuildPaginationQuery

Applies sorting and pagination:

```csharp
// Inside repository
return await BuildPaginationQuery(paginationQuery, query);
// Returns ItemCountResponse<T> with Items and Count
```

### Custom Repository Example with Query Building

```csharp
public class ProductRepository : BaseRepository<Product, AppDbContext>, IProductRepository
{
    public async Task<ItemCountResponse<ProductDTO>> SearchAsync(
        string searchTerm,
        Guid? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        PaginationQuery paginationQuery)
    {
        var query = _dbSet.Where(p => p.IsActive);

        // Apply custom filters
        if (!string.IsNullOrEmpty(searchTerm))
            query = query.Where(p => p.Name.Contains(searchTerm) || p.Sku.Contains(searchTerm));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId);

        if (minPrice.HasValue)
            query = query.Where(p => p.Price >= minPrice);

        if (maxPrice.HasValue)
            query = query.Where(p => p.Price <= maxPrice);

        // Project to DTO
        var projected = query
            .Include(p => p.Category)
            .Select(p => new ProductDTO
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                CategoryName = p.Category.Name
            });

        // Apply additional filters from PaginationQuery
        if (paginationQuery.Filters.Any())
        {
            projected = projected.Where(BuildDynamicFilter<ProductDTO>(paginationQuery));
        }

        // Apply sorting and pagination using ExpressionBuilder
        return await BuildPaginationQuery(paginationQuery, projected);
    }
}
```
