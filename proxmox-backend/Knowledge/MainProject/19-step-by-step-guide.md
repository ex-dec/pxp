# Step-by-Step Guide: Adding a New CRUD Feature

## Introduction

This guide walks through the complete process of adding a new CRUD feature to the boilerplate—from entity definition to fully functional API endpoints. Follow these steps in order, as later steps depend on earlier ones.

> **Example Scenario:** Adding a `Product` entity with CRUD endpoints.

---

## Step 1: Define the Entity

Create the entity class in `Domain/Entities/`:

**File:** `Domain/Entities/Product.cs`

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Sindika.AspNet.Common.Interfaces;

namespace Sindika.AspNet.{AppCode}.Domain.Entities
{
    [Table("dbs{appcode}_product")]
    public class Product : IBaseEntity
    {
        [Key]
        [Column("product_id")]
        public Guid Id { get; set; } = Guid.CreateVersion7();

        [Column("product_name")]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Column("product_code")]
        [MaxLength(255)]
        public string Code { get; set; } = string.Empty;

        [Column("product_description")]
        public string Description { get; set; } = string.Empty;

        [Column("product_price")]
        public decimal Price { get; set; } = 0;

        [Column("product_order")]
        public int Order { get; set; } = 0;

        [Column("product_isactive")]
        public bool IsActive { get; set; } = true;

        [Column("product_createddate")]
        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;

        [Column("product_updateddate")]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Column("product_deleteddate")]
        public DateTimeOffset? DeletedDate { get; set; }

        [Column("product_createdby")]
        public string? CreatedBy { get; set; }

        [Column("product_updatedby")]
        public string? UpdatedBy { get; set; }

        [Column("product_deletedby")]
        public string? DeletedBy { get; set; }
    }
}
```

---

## Step 2: Register in DbContext

**File:** `Infrastructure/DataContext/Context.cs`

```csharp
// Add DbSet property
public DbSet<Product> Products => Set<Product>();

// Add in OnModelCreating
modelBuilder.Entity<Product>()
    .HasIndex(c => new { c.IsActive, c.Code });
```

---

## Step 3: Create DTOs

### Detail DTO

**File:** `Application/DTOs/Product/ProductDTO.cs`

```csharp
namespace Sindika.AspNet.{AppCode}.Application.DTOs.Product
{
    public class ProductDTO
    {
        public Guid Id { get; set; } = Guid.CreateVersion7();
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; } = 0;
        public int Order { get; set; } = 0;
        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
```

### Pagination DTO

**File:** `Application/DTOs/Product/ProductPaginationDTO.cs`

```csharp
using Sindika.AspNet.Response;

namespace Sindika.AspNet.{AppCode}.Application.DTOs.Product
{
    public class ProductPaginationDTO : PaginationBaseItem
    {
        public Guid Id { get; set; } = Guid.CreateVersion7();
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; } = 0;
        public int Order { get; set; } = 0;
        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
```

### Parameter DTO

**File:** `Application/DTOs/Product/ProductParam.cs`

```csharp
namespace Sindika.AspNet.{AppCode}.Application.DTOs.Product
{
    public class ProductParam
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; } = 0;
        public int Order { get; set; } = 0;
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
```

---

## Step 4: Create Repository Interface and Implementation

### Interface

**File:** `Application/Interfaces/Repositories/IProductRepository.cs`

```csharp
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.Common.Interfaces;

namespace Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories
{
    public interface IProductRepository : IBaseRepository<Product> { }
}
```

### Implementation

**File:** `Infrastructure/Repositories/ProductRepository.cs`

```csharp
using Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories;
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.{AppCode}.Infrastructure.DataContext;
using Sindika.AspNet.Common.Interfaces;
using Sindika.AspNet.QueryBuilder.Repositories;

namespace Sindika.AspNet.{AppCode}.Infrastructure.Repositories
{
    public class ProductRepository : BaseRepository<Product, Context>, IProductRepository
    {
        public ProductRepository(IUnitOfWork<Context> unitOfWork)
            : base(unitOfWork) { }
    }
}
```

---

## Step 5: Create Service Interface and Implementation

### Interface

**File:** `Application/Interfaces/Services/IProductService.cs`

```csharp
using Sindika.AspNet.{AppCode}.Application.DTOs.Product;
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.Common.Interfaces;

namespace Sindika.AspNet.{AppCode}.Application.Interfaces.Services
{
    public interface IProductService
        : IBaseCrudService<Product, ProductDTO, ProductPaginationDTO, ProductParam> { }
}
```

### Implementation

**File:** `Application/Services/ProductService.cs`

```csharp
using Sindika.AspNet.{AppCode}.Application.DTOs.Product;
using Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories;
using Sindika.AspNet.{AppCode}.Application.Interfaces.Services;
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.{AppCode}.Infrastructure.DataContext;
using Sindika.AspNet.Common.Interfaces;
using Sindika.AspNet.Common.Services;

namespace Sindika.AspNet.{AppCode}.Application.Services
{
    public class ProductService
        : BaseCrudService<
            ProductService,
            Context,
            ProductDTO,
            ProductPaginationDTO,
            ProductParam,
            Product,
            IProductRepository
        >,
            IProductService
    {
        public ProductService(
            IConfiguration configuration,
            ILogger<ProductService> logger,
            IUnitOfWork<Context> unitOfWork,
            IProductRepository repository
        )
            : base(configuration, logger, unitOfWork, repository) { }
    }
}
```

---

## Step 6: Create Request Model

**File:** `API/Models/Product/ProductRequest.cs`

```csharp
using Sindika.AspNet.Validation.Attributes;

namespace Sindika.AspNet.{AppCode}.API.Models.Product
{
    public class ProductRequest
    {
        [Mandatory]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Mandatory]
        [MaxLength(255)]
        [SnakeCase]
        public string Code { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [PositiveNumber]
        public decimal Price { get; set; } = 0;

        [PositiveNumber]
        public int Order { get; set; } = 0;
    }
}
```

---

## Step 7: Create Controller

**File:** `API/Controllers/ProductController.cs`

```csharp
using Mapster;
using Microsoft.AspNetCore.Mvc;
using Sindika.AspNet.{AppCode}.API.Models.Product;
using Sindika.AspNet.{AppCode}.Application.DTOs.Product;
using Sindika.AspNet.{AppCode}.Application.Interfaces.Services;
using Sindika.AspNet.Authentication.Attributes;
using Sindika.AspNet.Request;
using Sindika.AspNet.Response;

namespace Sindika.AspNet.{AppCode}.API.Controllers
{
    [Page("product", "Product Management")]
    [PrivateScope]
    [ApiController]
    [Route("api/v1/product")]
    public class ProductController : BaseController
    {
        private readonly IConfiguration _configuration;
        private readonly IProductService _productService;

        public ProductController(
            IConfiguration configuration,
            IProductService productService)
        {
            _configuration = configuration;
            _productService = productService;
        }

        [Event("view")]
        [HttpPost("pagination")]
        public async Task<IActionResult> GetPagination(
            [FromBody] BaseRequest<PaginationQuery> request)
        {
            var response = await _productService.GetPaginationAsync(request.Data);
            return Ok(ResponseHelper.Success<object>(
                response, "Get paginated successfully",
                _productService.GetInfo()));
        }

        [Event("view")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById([FromRoute] Guid id)
        {
            var response = await _productService.GetAsync(id);
            return Ok(ResponseHelper.Success<object>(
                response, "Get data successfully",
                _productService.GetInfo()));
        }

        [Event("upsert")]
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] BaseRequest<ProductRequest> request)
        {
            var param = request.Data.Adapt<ProductParam>();
            param.CreatedBy = Name;
            var response = await _productService.CreateAsync(param);
            return Ok(ResponseHelper.Success<object>(
                response, "Create data successfully",
                _productService.GetInfo()));
        }

        [Event("upsert")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(
            [FromRoute] Guid id,
            [FromBody] BaseRequest<ProductRequest> request)
        {
            var param = request.Data.Adapt<ProductParam>();
            param.UpdatedBy = Name;
            var response = await _productService.UpdateAsync(param, id);
            return Ok(ResponseHelper.Success<object>(
                response, "Update data successfully",
                _productService.GetInfo()));
        }

        [Event("delete")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete([FromRoute] Guid id)
        {
            var response = await _productService.DeleteAsync(id);
            return Ok(ResponseHelper.Success<object>(
                response, "Delete data successfully",
                _productService.GetInfo()));
        }
    }
}
```

---

## Step 8: Register in DI

### `Extensions/ServiceExtensions.cs`

```csharp
services.AddScoped<IProductService, ProductService>();
```

### `Extensions/RepositoryExtensions.cs`

```csharp
services.AddScoped<IProductRepository, ProductRepository>();
```

---

## Step 9: Add Seed Data (Optional)

### Create Seeder

**File:** `Application/Seeders/ProductSeeder.cs`

```csharp
using Sindika.AspNet.{AppCode}.Domain.Entities;

namespace Sindika.AspNet.{AppCode}.Application.Seeders;

public class ProductSeeder
{
    public static List<Product> GetData()
    {
        return
        [
            new Product
            {
                Id = Guid.Parse("..."),
                Name = "Default Product",
                Code = "default_product",
                Description = "Default product description.",
                Price = 0,
                Order = 1,
                IsActive = true,
            },
        ];
    }
}
```

### Register in `AppSeederService`

```csharp
var productRepository = scope.ServiceProvider.GetRequiredService<IProductRepository>();
await SeedEntities(productRepository, ProductSeeder.GetData());
```

---

## Step 10: Create and Run Migration

```bash
dotnet ef migrations add AddProductEntity
dotnet ef database update
```

---

## Step 11: Seed Page/Event Permissions

In `AppSeederService`, add the page and event permissions for the new controller:

1. **Add Menu Entry** — So the page appears in navigation
2. **Add Page/Event Mappings** — For `[Page("product")]` + `[Event("view")]`, `[Event("upsert")]`, `[Event("delete")]`
3. **Add Profile Access** — Grant the appropriate profiles access to the product page/events
4. **Sync Cache** — Regenerate Redis cache for affected roles

---

## Summary — Files Created

| #   | File                                                        | Layer          |
| --- | ----------------------------------------------------------- | -------------- |
| 1   | `Domain/Entities/Product.cs`                                | Domain         |
| 2   | `Infrastructure/DataContext/Context.cs` (modified)          | Infrastructure |
| 3   | `Application/DTOs/Product/ProductDTO.cs`                    | Application    |
| 4   | `Application/DTOs/Product/ProductPaginationDTO.cs`          | Application    |
| 5   | `Application/DTOs/Product/ProductParam.cs`                  | Application    |
| 6   | `Application/Interfaces/Repositories/IProductRepository.cs` | Application    |
| 7   | `Infrastructure/Repositories/ProductRepository.cs`          | Infrastructure |
| 8   | `Application/Interfaces/Services/IProductService.cs`        | Application    |
| 9   | `Application/Services/ProductService.cs`                    | Application    |
| 10  | `API/Models/Product/ProductRequest.cs`                      | API            |
| 11  | `API/Controllers/ProductController.cs`                      | API            |
| 12  | `Extensions/ServiceExtensions.cs` (modified)                | Extensions     |
| 13  | `Extensions/RepositoryExtensions.cs` (modified)             | Extensions     |
| 14  | `Application/Seeders/ProductSeeder.cs` (optional)           | Application    |
| 15  | `Application/Seeders/AppSeederService.cs` (modified)        | Application    |

---

## Quick Reference — Naming Checklist

| Item           | Convention                                   | Example                                   |
| -------------- | -------------------------------------------- | ----------------------------------------- |
| Entity class   | PascalCase                                   | `Product`                                 |
| Table name     | `dbs{appcode}_{entity}`                      | `dbs001_product`                          |
| Column name    | `{entity}_{property}`                        | `product_name`                            |
| DbSet          | PascalCase plural                            | `Products`                                |
| Repository     | `I{Entity}Repository` / `{Entity}Repository` | `IProductRepository`                      |
| Service        | `I{Entity}Service` / `{Entity}Service`       | `IProductService`                         |
| Controller     | `{Entity}Controller`                         | `ProductController`                       |
| Route          | `api/v1/{entity}`                            | `api/v1/product`                          |
| Request model  | `{Entity}Request`                            | `ProductRequest`                          |
| DTO            | `{Entity}DTO`                                | `ProductDTO`                              |
| Pagination DTO | `{Entity}PaginationDTO`                      | `ProductPaginationDTO`                    |
| Param DTO      | `{Entity}Param`                              | `ProductParam`                            |
| Page attribute | `[Page("{entity}", "{Name}")]`               | `[Page("product", "Product Management")]` |
