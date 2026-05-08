# Excel Module Reference

This document provides comprehensive documentation for the Excel import/export functionality in the Sindika.AspNet.Common library.

## Table of Contents

- [Overview](#overview)
- [Workflow](#workflow)
- [Attributes](#attributes)
- [Result Classes](#result-classes)
- [Interfaces](#interfaces)
- [Implementation Guide](#implementation-guide)
- [Registration](#registration)

---

## Overview

The Excel module provides a complete solution for:

- **Template Generation**: Create Excel templates with column definitions and reference data
- **Import Preview**: Validate and preview data before submission
- **Import Submit**: Batch insert/update with transaction support
- **Permission Control**: Entity-level access control

---

## Workflow

```
┌─────────────────────────────────────────────────────────────────────┐
│                     Generate Template                                │
│   ExcelMetadataAttribute + ExcelColumnAttribute → Excel File        │
└───────────────────────────────┬─────────────────────────────────────┘
                                │
┌───────────────────────────────▼─────────────────────────────────────┐
│                      Preview Import                                  │
│   Excel File → IExcelValidator → IExcelPermission → Preview Result  │
└───────────────────────────────┬─────────────────────────────────────┘
                                │
┌───────────────────────────────▼─────────────────────────────────────┐
│                      Submit Import                                   │
│   Preview Result → IExcelMapper → Batch Insert/Update → Result      │
└─────────────────────────────────────────────────────────────────────┘
```

---

## Attributes

### ExcelMetadataAttribute

**Namespace:** `Sindika.AspNet.Common.ExcelTemplate`

Defines sheet-level metadata.

```csharp
[AttributeUsage(AttributeTargets.Class)]
public class ExcelMetadataAttribute : Attribute
{
    public string SheetName { get; set; }
    public string? SystemName { get; set; }
    public string? Version { get; set; }
    public string? Description { get; set; }
}
```

### ExcelColumnAttribute

**Namespace:** `Sindika.AspNet.Common.ExcelTemplate`

Defines column properties for import/export.

```csharp
[AttributeUsage(AttributeTargets.Property)]
public class ExcelColumnAttribute : Attribute
{
    public string Header { get; set; }
    public bool IsRequired { get; set; }
    public bool IsKey { get; set; }
    public bool Ignore { get; set; }
    public string? ReferenceSheet { get; set; }
    public string? ReferenceColumn { get; set; }
}
```

**Properties:**

| Property          | Type      | Description                                   |
| ----------------- | --------- | --------------------------------------------- |
| `Header`          | `string`  | Column header in Excel (required)             |
| `IsRequired`      | `bool`    | Validation: value must not be empty           |
| `IsKey`           | `bool`    | Used for update matching                      |
| `Ignore`          | `bool`    | Skip this column during import                |
| `ReferenceSheet`  | `string?` | Reference sheet name for validation           |
| `ReferenceColumn` | `string?` | Column in reference sheet to validate against |

**Example DTO:**

```csharp
[ExcelMetadata(SheetName = "Products", SystemName = "PROD", Version = "1.0")]
public class ProductExcelDTO
{
    [ExcelColumn(Header = "SKU", IsRequired = true, IsKey = true)]
    public string Sku { get; set; }

    [ExcelColumn(Header = "Product Name", IsRequired = true)]
    public string Name { get; set; }

    [ExcelColumn(Header = "Price", IsRequired = true)]
    public decimal Price { get; set; }

    [ExcelColumn(Header = "Category", ReferenceSheet = "Categories", ReferenceColumn = "Name")]
    public string? CategoryName { get; set; }

    [ExcelColumn(Header = "Notes", Ignore = true)]
    public string? InternalNotes { get; set; }
}
```

---

## Result Classes

### ImportPreviewResult

```csharp
public class ImportPreviewResult<TTemplate, TEntity>
{
    public ImportSummary Summary { get; set; }
    public List<ImportRowResult<TTemplate, TEntity>> Rows { get; set; }
}
```

### ImportSummary

```csharp
public class ImportSummary
{
    public string FilePath { get; set; }
    public int TotalRows { get; set; }
    public int ValidRows { get; set; }
    public int ErrorRows { get; set; }
    public int InsertRows { get; set; }
    public int UpdateRows { get; set; }
    public int SkipRows { get; set; }
}
```

### ImportRowResult

```csharp
public class ImportRowResult<TTemplate, TEntity>
{
    public int RowNumber { get; set; }
    public ImportAction Action { get; set; }  // Insert, Update, Skip, Error
    public string? Category { get; set; }      // Error category
    public List<ImportCellResult> Cells { get; set; }
    public TTemplate? Dto { get; set; }
    public TEntity? Entity { get; set; }
}

public enum ImportAction
{
    Insert,
    Update,
    Skip,
    Error
}
```

### ImportCellResult

```csharp
public class ImportCellResult
{
    public string Field { get; set; }
    public object? Value { get; set; }
    public List<string> Errors { get; set; }
}
```

### ImportSubmitResult

```csharp
public class ImportSubmitResult<TTemplate, TEntity>
{
    public int TotalProcessed { get; set; }
    public int InsertedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<ImportSubmitError> Errors { get; set; }
}
```

### ImportSubmitError

```csharp
public class ImportSubmitError
{
    public int RowNumber { get; set; }
    public string? Field { get; set; }
    public string Message { get; set; }
    public Exception? Exception { get; set; }
}
```

### PermissionInfo

```csharp
public class PermissionInfo<TEntity>
{
    public bool IsAllowed { get; set; }
    public TEntity? Entity { get; set; }
}
```

### ReferenceSheet

```csharp
public class ReferenceSheet
{
    public string SheetName { get; set; }
    public Type EntityType { get; set; }
    public List<string> Columns { get; set; }
    public IEnumerable<object> Data { get; set; }
}
```

---

## Interfaces

### IExcelValidator\<TDto\>

Validates each row during preview.

```csharp
public interface IExcelValidator<TDto>
{
    Task InitializeAsync();
    Task<List<string>> ValidateAsync(TDto dto);
}
```

### IExcelPermission\<TEntity\>

Determines insert/update/skip permissions.

```csharp
public interface IExcelPermission<TEntity>
{
    Task<IDictionary<string, PermissionInfo<TEntity>>> PermissionAsync(Dictionary<string, object>? param = null);
}
```

### IExcelMapper\<TDto, TEntity\>

Maps validated DTO to entity.

```csharp
public interface IExcelMapper<TDto, TEntity>
{
    Task<TEntity> MapAsync(TDto dto, TEntity? existing);
}
```

### IExcelTemplate

Generates Excel template file.

```csharp
public interface IExcelTemplate
{
    byte[] GenerateTemplate<TDto, TEntity>(
        IEnumerable<TEntity>? existingData = null,
        string? author = null,
        IEnumerable<ReferenceSheet>? referenceSheets = null);
}
```

### IExcelTemplateWorkflowService

Orchestrates the complete workflow.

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
        IExcelPermission<TEntity> permission);

    Task<ImportSubmitResult<TTemplate, TEntity>> SubmitImportAsync<TTemplate, TEntity, TContext>(
        ImportPreviewResult<TTemplate, TEntity> preview,
        IExcelMapper<TTemplate, TEntity> mapper,
        int batchSize = 200,
        Func<List<(TTemplate Dto, TEntity Entity)>, TContext, Task>? afterInsertAsync = null,
        Func<List<(TTemplate Dto, TEntity Entity)>, TContext, Task>? afterUpdateAsync = null,
        CancellationToken cancellationToken = default);
}
```

---

## Implementation Guide

### 1. Create Excel DTO

```csharp
[ExcelMetadata(SheetName = "Products", SystemName = "PROD")]
public class ProductExcelDTO
{
    [ExcelColumn(Header = "SKU", IsRequired = true, IsKey = true)]
    public string Sku { get; set; } = string.Empty;

    [ExcelColumn(Header = "Name", IsRequired = true)]
    public string Name { get; set; } = string.Empty;

    [ExcelColumn(Header = "Price", IsRequired = true)]
    public decimal Price { get; set; }

    [ExcelColumn(Header = "Category", ReferenceSheet = "Categories", ReferenceColumn = "Name")]
    public string? CategoryName { get; set; }
}
```

### 2. Create Validator

```csharp
public class ProductExcelValidator : IExcelValidator<ProductExcelDTO>
{
    private readonly IProductRepository _productRepository;
    private HashSet<string> _existingSkus = new();

    public ProductExcelValidator(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task InitializeAsync()
    {
        var products = await _productRepository.GetsAsync();
        _existingSkus = products.Select(p => p.Sku).ToHashSet();
    }

    public Task<List<string>> ValidateAsync(ProductExcelDTO dto)
    {
        var errors = new List<string>();

        if (dto.Price <= 0)
            errors.Add("Price must be greater than zero");

        if (dto.Name.Length > 200)
            errors.Add("Name cannot exceed 200 characters");

        return Task.FromResult(errors);
    }
}
```

### 3. Create Permission Handler

```csharp
public class ProductExcelPermission : IExcelPermission<Product>
{
    private readonly IProductRepository _productRepository;

    public ProductExcelPermission(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<IDictionary<string, PermissionInfo<Product>>> PermissionAsync(
        Dictionary<string, object>? param = null)
    {
        var products = await _productRepository.GetsAsync();

        return products.ToDictionary(
            p => p.Sku,
            p => new PermissionInfo<Product>
            {
                IsAllowed = true,
                Entity = p
            });
    }
}
```

### 4. Create Mapper

```csharp
public class ProductExcelMapper : IExcelMapper<ProductExcelDTO, Product>
{
    private readonly ICategoryRepository _categoryRepository;

    public ProductExcelMapper(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<Product> MapAsync(ProductExcelDTO dto, Product? existing)
    {
        var entity = existing ?? new Product();

        entity.Sku = dto.Sku;
        entity.Name = dto.Name;
        entity.Price = dto.Price;

        if (!string.IsNullOrEmpty(dto.CategoryName))
        {
            var category = await _categoryRepository
                .GetByPredicateAsync<Category>(c => c.Name == dto.CategoryName);
            entity.CategoryId = category?.Id;
        }

        return entity;
    }
}
```

### 5. Create Controller Endpoints

```csharp
[ApiController]
[Route("api/products/excel")]
public class ProductExcelController : ControllerBase
{
    private readonly IExcelTemplateWorkflowService _workflowService;
    private readonly IExcelValidatorFactory _validatorFactory;
    private readonly IExcelPermissionFactory _permissionFactory;
    private readonly IExcelMapperFactory _mapperFactory;
    private readonly IProductRepository _productRepository;

    [HttpGet("template")]
    public async Task<IActionResult> DownloadTemplate()
    {
        var bytes = await _workflowService.GenerateTemplateAsync<ProductExcelDTO, Product>(
            async () => await _productRepository.GetsAsync(),
            author: User.Identity?.Name,
            referenceSheets: new[]
            {
                new ReferenceSheet
                {
                    SheetName = "Categories",
                    EntityType = typeof(Category),
                    Columns = new List<string> { "Name" },
                    Data = await _categoryRepository.GetsAsync()
                }
            });

        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "products-template.xlsx");
    }

    [HttpPost("preview")]
    public async Task<IActionResult> PreviewImport(IFormFile file)
    {
        using var stream = file.OpenReadStream();

        var validators = new[] { _validatorFactory.Create<ProductExcelDTO>() };
        var permission = _permissionFactory.Create<Product>();

        var preview = await _workflowService.PreviewImportAsync<ProductExcelDTO, Product>(
            stream,
            file.FileName,
            validators,
            permission);

        return Ok(preview);
    }

    [HttpPost("submit")]
    public async Task<IActionResult> SubmitImport([FromBody] ImportPreviewResult<ProductExcelDTO, Product> preview)
    {
        var mapper = _mapperFactory.Create<ProductExcelDTO, Product>();

        var result = await _workflowService.SubmitImportAsync<ProductExcelDTO, Product, AppDbContext>(
            preview,
            mapper,
            batchSize: 100,
            afterInsertAsync: async (items, context) =>
            {
                // Post-insert logic (e.g., sync to external system)
            },
            afterUpdateAsync: async (items, context) =>
            {
                // Post-update logic
            });

        return Ok(result);
    }
}
```

---

## Registration

### Automatic Registration

Use `AddExcelTools()` to auto-discover and register all Excel components:

```csharp
// Program.cs
builder.Services.AddExcelTools();
```

This scans the calling assembly for:

- `IExcelValidator<T>` implementations
- `IExcelPermission<T>` implementations
- `IExcelMapper<TDto, TEntity>` implementations
- Registers factories for each

### Manual Registration

```csharp
// Core services
builder.Services.AddScoped<IExcelTemplate, ExcelTemplate>();
builder.Services.AddScoped<IExcelTemplateWorkflowService, ExcelTemplateWorkflowService>();

// Validators
builder.Services.AddScoped<IExcelValidator<ProductExcelDTO>, ProductExcelValidator>();
builder.Services.AddScoped<IExcelValidatorFactory, ExcelValidatorFactory>();

// Permissions
builder.Services.AddScoped<IExcelPermission<Product>, ProductExcelPermission>();
builder.Services.AddScoped<IExcelPermissionFactory, ExcelPermissionFactory>();

// Mappers
builder.Services.AddScoped<IExcelMapper<ProductExcelDTO, Product>, ProductExcelMapper>();
builder.Services.AddScoped<IExcelMapperFactory, ExcelMapperFactory>();
```
