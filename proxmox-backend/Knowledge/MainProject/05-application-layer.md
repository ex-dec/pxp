# Application Layer

## Introduction

The Application layer contains all business logic, service interfaces, service implementations, and Data Transfer Objects (DTOs). It acts as the intermediary between the API layer (controllers) and the Infrastructure layer (repositories/database). The boilerplate provides powerful generic base classes from `Sindika.AspNet.Common` that automate standard CRUD operations.

---

## Directory Structure

```
Application/
├── DTOs/                          # Data Transfer Objects
│   ├── Example/
│   │   ├── ExampleDTO.cs          # Detail response DTO
│   │   ├── ExamplePaginationDTO.cs  # Pagination item DTO
│   │   └── ExampleParam.cs        # Create/update parameter DTO
│   └── {Feature}/
│       ├── {Feature}DTO.cs
│       ├── {Feature}PaginationDTO.cs
│       └── {Feature}Param.cs
├── Interfaces/
│   ├── Repositories/
│   │   └── IExampleRepository.cs
│   └── Services/
│       └── IExampleService.cs
├── Services/
│   ├── ExampleService.cs          # Standard CRUD service
│   ├── AuthService.cs             # Non-CRUD service
│   ├── FileService.cs             # Non-CRUD service
│   └── {Feature}Service.cs
└── Seeders/
    ├── AppSeederService.cs        # Main seeder orchestrator
    └── ExampleSeeder.cs           # Entity-specific seed data
```

**Namespace:**

- `Sindika.AspNet.{AppCode}.Application.DTOs.{Feature}`
- `Sindika.AspNet.{AppCode}.Application.Interfaces.Services`
- `Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories`
- `Sindika.AspNet.{AppCode}.Application.Services`
- `Sindika.AspNet.{AppCode}.Application.Seeders`

---

## Service Patterns

The boilerplate offers two base service classes from `Sindika.AspNet.Common.Services`:

### 1. `BaseCrudService` — For Standard CRUD Entities

Used when the entity needs standard Create, Read, Update, Delete, and Pagination operations.

**Generic Type Parameters:**

```
BaseCrudService<TService, TContext, TDTO, TPaginationDTO, TParam, TEntity, TRepository>
```

| Parameter        | Description                                |
| ---------------- | ------------------------------------------ |
| `TService`       | The concrete service class itself          |
| `TContext`       | The DbContext type (e.g., `Context`)       |
| `TDTO`           | Detail DTO for single-record responses     |
| `TPaginationDTO` | Pagination item DTO for list responses     |
| `TParam`         | Parameter DTO for create/update operations |
| `TEntity`        | Domain entity type                         |
| `TRepository`    | Repository interface type                  |

**Provided Operations:**

- `CreateAsync(TParam param)` — Create a new entity
- `UpdateAsync(TParam param, Guid id)` — Update an existing entity
- `DeleteAsync(Guid id)` — Soft delete an entity
- `GetAsync(Guid id)` — Get entity by ID (returns `TDTO`)
- `GetPaginationAsync(PaginationQuery query)` — Paginated list (returns `PaginationResponse<TPaginationDTO>`)
- `GetInfo()` — Returns service metadata for response enrichment

### 2. `BaseAppService` — For Non-CRUD Services

Used for services that don't follow the standard CRUD pattern (e.g., authentication, file management, custom business logic).

**Generic Type Parameters:**

```
BaseAppService<TService, TContext>
```

| Parameter  | Description                       |
| ---------- | --------------------------------- |
| `TService` | The concrete service class itself |
| `TContext` | The DbContext type                |

---

## Service Interface Definition

### CRUD Service Interface

For standard CRUD entities, the interface extends `IBaseCrudService`:

```csharp
using Sindika.AspNet.{AppCode}.Application.DTOs.{Feature};
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.Common.Interfaces;

namespace Sindika.AspNet.{AppCode}.Application.Interfaces.Services
{
    public interface I{Feature}Service
        : IBaseCrudService<{Entity}, {Feature}DTO, {Feature}PaginationDTO, {Feature}Param> { }
}
```

**Concrete Example:**

```csharp
public interface IExampleService
    : IBaseCrudService<Example, ExampleDTO, ExamplePaginationDTO, ExampleParam> { }
```

The `IBaseCrudService<TEntity, TDTO, TPaginationDTO, TParam>` interface provides:

- `Task<Guid> CreateAsync(TParam param)`
- `Task<Guid> UpdateAsync(TParam param, Guid id)`
- `Task<Guid> DeleteAsync(Guid id)`
- `Task<TDTO> GetAsync(Guid id)`
- `Task<PaginationResponse<TPaginationDTO>> GetPaginationAsync(PaginationQuery query)`
- `object? GetInfo()`

### Non-CRUD Service Interface

For services that don't follow CRUD patterns, extend `IBaseService`:

```csharp
using Sindika.AspNet.Common.Interfaces;

namespace Sindika.AspNet.{AppCode}.Application.Interfaces.Services
{
    public interface IFileService : IBaseService
    {
        Task UploadFile(string filePath, Stream content);
        Task<Stream> GetFile(string filePath);
    }
}
```

---

## Service Implementation

### CRUD Service Implementation

```csharp
using Sindika.AspNet.{AppCode}.Application.DTOs.{Feature};
using Sindika.AspNet.{AppCode}.Application.Interfaces.Repositories;
using Sindika.AspNet.{AppCode}.Application.Interfaces.Services;
using Sindika.AspNet.{AppCode}.Domain.Entities;
using Sindika.AspNet.{AppCode}.Infrastructure.DataContext;
using Sindika.AspNet.Common.Interfaces;
using Sindika.AspNet.Common.Services;

namespace Sindika.AspNet.{AppCode}.Application.Services
{
    public class {Feature}Service
        : BaseCrudService<
            {Feature}Service,
            Context,
            {Feature}DTO,
            {Feature}PaginationDTO,
            {Feature}Param,
            {Entity},
            I{Feature}Repository
        >,
            I{Feature}Service
    {
        public {Feature}Service(
            IConfiguration configuration,
            ILogger<{Feature}Service> logger,
            IUnitOfWork<Context> unitOfWork,
            I{Feature}Repository repository
        )
            : base(configuration, logger, unitOfWork, repository) { }
    }
}
```

**Concrete Example:**

```csharp
public class ExampleService
    : BaseCrudService<
        ExampleService,
        Context,
        ExampleDTO,
        ExamplePaginationDTO,
        ExampleParam,
        Example,
        IExampleRepository
    >,
        IExampleService
{
    public ExampleService(
        IConfiguration configuration,
        ILogger<ExampleService> logger,
        IUnitOfWork<Context> unitOfWork,
        IExampleRepository repository
    )
        : base(configuration, logger, unitOfWork, repository) { }
}
```

> **Note:** For standard CRUD services, the class body is empty—all operations are provided by `BaseCrudService`.

### Non-CRUD Service Implementation

```csharp
public class FileService : BaseAppService<FileService, Context>, IFileService
{
    private readonly IStorageService _storageService;

    public FileService(
        IConfiguration configuration,
        ILogger<FileService> logger,
        IUnitOfWork<Context> unitOfWork,
        IStorageService storageService
    ) : base(configuration, logger, unitOfWork)
    {
        _storageService = storageService;
    }

    public async Task UploadFile(string filePath, Stream content)
    {
        try
        {
            StartOperation("UPSERT");
            await _storageService.UploadFile(filePath, content);
        }
        finally
        {
            EndOperation();
        }
    }

    public async Task<Stream> GetFile(string filePath)
    {
        try
        {
            StartOperation("GET");
            var stream = await _storageService.GetFile(filePath);
            if (stream == null || stream.Length == 0)
            {
                throw new FileNotFoundException("The requested file is not found or is empty.");
            }
            return stream;
        }
        finally
        {
            EndOperation();
        }
    }
}
```

### Operation Lifecycle Methods

Both `BaseCrudService` and `BaseAppService` provide lifecycle methods for operation tracking:

| Method                        | Description                                                               |
| ----------------------------- | ------------------------------------------------------------------------- |
| `StartOperation(string type)` | Mark the beginning of an operation (`"GET"`, `"UPSERT"`, `"GET\|UPSERT"`) |
| `EndOperation()`              | Mark the end of the operation                                             |
| `AppendRecords(string? id)`   | Log a record ID that was processed                                        |

These methods must be used in a `try/finally` pattern:

```csharp
try
{
    StartOperation("GET");
    // ... business logic ...
}
finally
{
    EndOperation();
}
```

### Service with Transaction Management

For services that need explicit transaction control:

```csharp
public async Task<TokenDTO> GetToken(TokenParam param)
{
    await _unitOfWork.BeginTransactionAsync();
    try
    {
        StartOperation("GET|UPSERT");
        // ... business logic ...
        await _unitOfWork.CommitAsync();
        return result;
    }
    catch (Exception)
    {
        await _unitOfWork.RollbackAsync();
        throw;
    }
    finally
    {
        EndOperation();
    }
}
```

---

## Data Transfer Objects (DTOs)

Each feature requires three DTO classes:

### 1. Detail DTO — `{Feature}DTO`

Used for single-record responses (e.g., Get by ID):

```csharp
namespace Sindika.AspNet.{AppCode}.Application.DTOs.{Feature}
{
    public class {Feature}DTO
    {
        public Guid Id { get; set; } = Guid.CreateVersion7();
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        // ... feature-specific fields ...
        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
```

### 2. Pagination DTO — `{Feature}PaginationDTO`

Used for paginated list responses. **Must extend `PaginationBaseItem`** from `Sindika.AspNet.Response`:

```csharp
using Sindika.AspNet.Response;

namespace Sindika.AspNet.{AppCode}.Application.DTOs.{Feature}
{
    public class {Feature}PaginationDTO : PaginationBaseItem
    {
        public Guid Id { get; set; } = Guid.CreateVersion7();
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        // ... fields to show in list view ...
        public DateTimeOffset CreatedDate { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
```

> **Critical:** The `PaginationBaseItem` base class is required for the `BaseRepository` pagination query builder to function correctly.

### 3. Parameter DTO — `{Feature}Param`

Used for create and update operations. Contains only the fields that can be set by the user:

```csharp
namespace Sindika.AspNet.{AppCode}.Application.DTOs.{Feature}
{
    public class {Feature}Param
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        // ... writable fields only ...
        public string? CreatedBy { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
```

> **Note:** The `CreatedBy` and `UpdatedBy` fields are set by the controller before passing to the service (extracted from JWT claims via `BaseController.Name`).

### DTO Property Mapping

`BaseCrudService` uses **Mapster** for automatic mapping between entities and DTOs. Property names must match between the entity and DTOs for automatic mapping to work. No explicit mapping configuration is needed when property names are identical.

---

## Overriding BaseCrudService Methods

When you need to customize the default CRUD behavior, override the relevant methods:

```csharp
public class ProductService
    : BaseCrudService<ProductService, Context, ProductDTO, ProductPaginationDTO,
                      ProductParam, Product, IProductRepository>,
      IProductService
{
    public ProductService(
        IConfiguration configuration,
        ILogger<ProductService> logger,
        IUnitOfWork<Context> unitOfWork,
        IProductRepository repository
    ) : base(configuration, logger, unitOfWork, repository) { }

    // Override to add custom logic before/after creation
    public override async Task<Guid> CreateAsync(ProductParam param)
    {
        // Custom validation or business logic
        if (string.IsNullOrEmpty(param.Code))
        {
            param.Code = GenerateCode(param.Name);
        }

        return await base.CreateAsync(param);
    }
}
```

---

## Service Constructor Dependencies

### Standard CRUD Service Constructor

```csharp
public {Feature}Service(
    IConfiguration configuration,       // App configuration
    ILogger<{Feature}Service> logger,    // Typed logger
    IUnitOfWork<Context> unitOfWork,     // Database transaction management
    I{Feature}Repository repository      // Data access repository
)
    : base(configuration, logger, unitOfWork, repository) { }
```

### Non-CRUD Service Constructor

```csharp
public {Feature}Service(
    IConfiguration configuration,
    ILogger<{Feature}Service> logger,
    IUnitOfWork<Context> unitOfWork,
    // ... additional service-specific dependencies ...
) : base(configuration, logger, unitOfWork)
{
    // ... assign additional dependencies ...
}
```

### Accessing Base Class Members

Both base service classes provide protected members:

| Member           | Type                    | Description                     |
| ---------------- | ----------------------- | ------------------------------- |
| `_configuration` | `IConfiguration`        | Application configuration       |
| `_logger`        | `ILogger<TService>`     | Typed logger instance           |
| `_unitOfWork`    | `IUnitOfWork<TContext>` | Unit of Work for transactions   |
| `_repository`    | `TRepository`           | Repository instance (CRUD only) |
