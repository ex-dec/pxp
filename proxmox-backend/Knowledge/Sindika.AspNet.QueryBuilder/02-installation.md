# Installation Guide

## NuGet Package Installation

The Sindika.AspNet.QueryBuilder library is distributed as a NuGet package. You can install it using the following methods:

### .NET CLI

```bash
dotnet add package Sindika.AspNet.QueryBuilder
```

### Package Manager Console

```powershell
Install-Package Sindika.AspNet.QueryBuilder
```

### PackageReference

Add the following to your `.csproj` file:

```xml
<PackageReference Include="Sindika.AspNet.QueryBuilder" Version="1.5.0" />
```

## Required Dependencies

The following packages will be automatically installed as dependencies:

| Package                          | Version | Description               |
| -------------------------------- | ------- | ------------------------- |
| `Microsoft.EntityFrameworkCore`  | 9.0.0   | Entity Framework Core ORM |
| `Newtonsoft.Json`                | 13.0.3  | JSON serialization        |
| `Sindika.AspNet.RequestResponse` | 1.3.0   | Request/response DTOs     |

## Framework Requirements

- **.NET 9.0** or later
- **C# 12** or later (recommended)

## Namespace Imports

Add the following namespace imports to your code files:

```csharp
using Sindika.AspNet.QueryBuilder.Builders;
using Sindika.AspNet.Request;
using Sindika.AspNet.Response;
```

## Basic Setup

### 1. Create an ExpressionBuilder Instance

```csharp
var expressionBuilder = new ExpressionBuilder();
```

> **Note**: `ExpressionBuilder` has a parameterless constructor and can be instantiated directly or registered in the DI container.

### 2. Register in Dependency Injection (Optional)

You can register the `ExpressionBuilder` as a service in your `Program.cs` or `Startup.cs`:

```csharp
// Register as singleton (recommended - stateless class)
builder.Services.AddSingleton<ExpressionBuilder>();

// Or register as scoped
builder.Services.AddScoped<ExpressionBuilder>();
```

### 3. Inject and Use in Services

```csharp
public class ProductService
{
    private readonly ExpressionBuilder _expressionBuilder;
    private readonly AppDbContext _context;

    public ProductService(ExpressionBuilder expressionBuilder, AppDbContext context)
    {
        _expressionBuilder = expressionBuilder;
        _context = context;
    }

    public async Task<ItemCountResponse<Product>> GetProductsAsync(PaginationQuery query)
    {
        var queryable = _context.Products.AsQueryable();
        return await _expressionBuilder.BuildPaginationQuery(query, queryable);
    }
}
```

## Verification

To verify the installation, try the following code:

```csharp
using Sindika.AspNet.QueryBuilder.Builders;
using Sindika.AspNet.Request;

// Create a simple pagination query
var query = new PaginationQuery
{
    Filters = new List<Filter>(),
    Sorts = new List<Sort>(),
    Pagination = new Pagination { Page = 1, PageSize = 10 }
};

// Create the expression builder
var builder = new ExpressionBuilder();

// This should compile and run without errors
Console.WriteLine("Sindika.AspNet.QueryBuilder installed successfully!");
```

## Related Documentation

- [ExpressionBuilder Class](./03-expression-builder.md)
- [Filter Operators Reference](./04-filter-operators.md)
- [Usage Examples](./10-examples.md)
