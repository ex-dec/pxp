# Sindika.AspNet.Common Library

## Introduction

**Sindika.AspNet.Common** is a comprehensive .NET 9 library that provides a complete infrastructure for building enterprise-grade ASP.NET applications. It includes base classes, interfaces, and utilities for implementing the Repository Pattern, Unit of Work, CRUD services, Excel import/export, caching, user context management, workflow execution, and dynamic expression parsing.

## Package Information

| Property         | Value                                                                            |
| ---------------- | -------------------------------------------------------------------------------- |
| Package ID       | `Sindika.AspNet.Common`                                                          |
| Version          | `1.14.2`                                                                         |
| Target Framework | `.NET 9.0`                                                                       |
| License          | MIT                                                                              |
| Repository       | [GitLab](https://gitlab.com/sindika/research/nedoplatform/sindika.aspnet.common) |

## Dependencies

| Package                                 | Version | Purpose                                    |
| --------------------------------------- | ------- | ------------------------------------------ |
| `Sindika.AspNet.RequestResponse`        | 1.3.1   | Request/Response models, pagination        |
| `Sindika.AspNet.Exception`              | 1.0.0   | Standardized exception handling            |
| `Sindika.AspNet.QueryBuilder`           | 1.5.0   | Dynamic query building, filtering, sorting |
| `DynamicExpresso.Core`                  | 2.19.3  | Runtime expression parsing                 |
| `Microsoft.EntityFrameworkCore.Tools`   | 9.0.0   | EF Core tooling                            |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 9.0.0   | PostgreSQL provider                        |
| `Mapster`                               | 7.4.0   | Object mapping                             |
| `StackExchange.Redis`                   | 2.8.16  | Redis caching                              |
| `ClosedXML`                             | 0.101.0 | Excel file handling                        |

## Architecture Overview

```
┌──────────────────────────────────────────────────────────────────────────────┐
│                           Controller Layer                                    │
│                  (Your API Controllers)                                      │
├──────────────────────────────────────────────────────────────────────────────┤
│                           Service Layer                                       │
│  ┌─────────────────────────────────────────────────────────────────────────┐ │
│  │ GenericService / BaseCrudService / BaseCrudTransactionService          │ │
│  │   └── implements IGenericService / IBaseCrudService                   │ │
│  │   └── uses IDynamicParser for expression filtering                    │ │
│  │   └── uses IUserContextAccessor for user information                  │ │
│  └─────────────────────────────────────────────────────────────────────────┘ │
├──────────────────────────────────────────────────────────────────────────────┤
│                         Repository Layer                                      │
│  ┌─────────────────────────────────────────────────────────────────────────┐ │
│  │ GenericRepository / BaseRepository                                     │ │
│  │   └── implements IGenericRepository / IBaseRepository                 │ │
│  │   └── extends ExpressionBuilder (from QueryBuilder)                   │ │
│  └─────────────────────────────────────────────────────────────────────────┘ │
├──────────────────────────────────────────────────────────────────────────────┤
│                      Infrastructure Layer                                     │
│  ┌────────────────┐ ┌────────────────┐ ┌─────────────────┐ ┌──────────────┐ │
│  │  UnitOfWork    │ │  CacheService  │ │ UserContext     │ │ Workflow     │ │
│  │  (Transactions)│ │  (Redis)       │ │ Accessor        │ │ (Execution)  │ │
│  └────────────────┘ └────────────────┘ └─────────────────┘ └──────────────┘ │
├──────────────────────────────────────────────────────────────────────────────┤
│                         Data Layer                                            │
│  ┌─────────────────────────────────────────────────────────────────────────┐ │
│  │ Entity Framework Core + PostgreSQL                                     │ │
│  │ Pre-built Entities: User, Role, Organization, Menu, Calendar, etc.   │ │
│  └─────────────────────────────────────────────────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────────────────┘
```

## Quick Start

### 1. Install Package

```bash
dotnet add package Sindika.AspNet.Common --version 1.14.2
```

### 2. Register Services

```csharp
// Program.cs
using Sindika.AspNet.Common.Extensions;
using Sindika.AspNet.Common.Interfaces;
using Sindika.AspNet.Common.Services;
using Sindika.AspNet.Common.Repositories;
using Sindika.AspNet.Common.Parsers;
using Sindika.AspNet.Common.Models;

var builder = WebApplication.CreateBuilder(args);

// Database Context
builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

// Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")));

// Transaction Options
builder.Services.AddScoped<TransactionOption>();

// Core Infrastructure
builder.Services.AddScoped<IUnitOfWork<AppDbContext>, UnitOfWork<AppDbContext>>();
builder.Services.AddScoped<ICacheService, CacheService<AppDbContext>>();
builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
builder.Services.AddScoped<IDynamicParser, DynamicParser>();
builder.Services.AddScoped<IWorkflow<AppDbContext>, Workflow<AppDbContext>>();
builder.Services.AddScoped<IAsyncFunctionCache, AsyncFunctionCache>();

// Expression Interpreter Factory (required for DynamicParser)
builder.Services.AddScoped<IExpressionInterpreterFactory, ExpressionInterpreterFactory>();

// Generic Repository and Service
builder.Services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));
builder.Services.AddScoped(typeof(IGenericService<,,,,>), typeof(GenericService<,,,,>));

// Excel Tools (auto-discovers validators, permissions, mappers)
builder.Services.AddExcelTools();

// Your custom repositories and services
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();
```

### 3. Create Repository

```csharp
public interface IProductRepository : IBaseRepository<Product> { }

public class ProductRepository : BaseRepository<Product, AppDbContext>, IProductRepository
{
    public ProductRepository(IUnitOfWork<AppDbContext> unitOfWork)
        : base(unitOfWork) { }
}
```

### 4. Create Service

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
        : base(configuration, logger, unitOfWork, repository, userContext, parser) { }
}
```

## Namespace Reference

| Namespace                             | Description                                                        |
| ------------------------------------- | ------------------------------------------------------------------ |
| `Sindika.AspNet.Common.Interfaces`    | Core interfaces (IBaseEntity, IUnitOfWork, IBaseCrudService, etc.) |
| `Sindika.AspNet.Common.Repositories`  | Base repository classes and interfaces                             |
| `Sindika.AspNet.Common.Services`      | Service implementations (CRUD, Workflow, Cache, etc.)              |
| `Sindika.AspNet.Common.Entities`      | Pre-built entity models (User, Role, Organization, etc.)           |
| `Sindika.AspNet.Common.ExcelTemplate` | Excel import/export classes and attributes                         |
| `Sindika.AspNet.Common.Models`        | Data models (UserContext, TransactionOption, CacheEntry)           |
| `Sindika.AspNet.Common.Utilities`     | Utility classes (PaginationUtils, CalendarUtils, etc.)             |
| `Sindika.AspNet.Common.Parsers`       | Dynamic expression parsing                                         |
| `Sindika.AspNet.Common.Attributes`    | Custom attributes (NonTransactionalAttribute)                      |
| `Sindika.AspNet.Common.Decorators`    | Service decorators (WorkflowAwareServiceDecorator)                 |
| `Sindika.AspNet.Common.Extensions`    | Extension methods for DI registration                              |

## Documentation Index

1. [Overview](01-overview.md) - This document
2. [Interfaces](02-interfaces.md) - All interface contracts
3. [Services](03-services.md) - Service implementations
4. [Repositories](04-repositories.md) - Repository pattern implementation
5. [Excel Module](05-excel-module.md) - Excel import/export guide
6. [Entities](06-entities.md) - Pre-built entity models
7. [Utilities & Helpers](07-utilities.md) - Utility classes and parsers
8. [API Quick Reference](08-api-reference.md) - Quick API reference

## License

MIT © PT Sinergi Dimensi Informatika 2025
