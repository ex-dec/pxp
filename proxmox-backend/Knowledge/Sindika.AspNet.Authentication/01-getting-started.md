# Getting Started with Sindika.AspNet.Authentication

This guide walks you through setting up and configuring the authentication library in your ASP.NET Core application.

## Prerequisites

- .NET 9.0 SDK or later
- PostgreSQL database
- Redis cache server (for role-based authorization caching)

## Step 1: Install the Package

```bash
dotnet add package Sindika.AspNet.Authentication
```

## Step 2: Configure Application Settings

Add the following configuration to your `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=myapp;Username=postgres;Password=yourpassword"
  },
  "Jwt": {
    "SecretKey": "your-256-bit-secret-key-here-minimum-32-characters",
    "Issuer": "https://your-app.com",
    "Audience": "https://your-app.com"
  },
  "Security": {
    "Provider": "Argon2id",
    "Argon2id": {
      "PasswordHash": {
        "MemorySizeKb": 131072,
        "Iterations": 3,
        "Parallelism": 4,
        "SaltSize": 16,
        "HashSize": 32
      }
    }
  },
  "Redis": {
    "ConnectionString": "localhost:6379"
  }
}
```

## Step 3: Create Your Application Context

Extend `AuthContext` to include your custom entities:

```csharp
using Microsoft.EntityFrameworkCore;
using Sindika.AspNet.Authentication.Data;

namespace MyApp.Data
{
    public class MyAppContext : AuthContext
    {
        public MyAppContext(DbContextOptions<AuthContext> options)
            : base(options)
        {
        }

        // Add your custom DbSets here
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Order> Orders => Set<Order>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Add your custom entity configurations
            modelBuilder.Entity<Product>().HasIndex(p => new { p.IsActive, p.Code });
        }
    }
}
```

## Step 4: Register Services in Program.cs

```csharp
using Microsoft.EntityFrameworkCore;
using Sindika.AspNet.Authentication.Data;
using Sindika.AspNet.Authentication.Extensions;
using Sindika.AspNet.Authentication.Middleware;
using Sindika.AspNet.Common.Extensions;
using Sindika.AspNet.Connection.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Register PostgreSQL connection manager
builder.Services.AddPostgresqlConnection(builder.Configuration);

// Register common services (includes cache service, unit of work)
builder.Services.AddCommonServices<AuthContext>(builder.Configuration);

// Register authentication/authorization services
builder.Services.AddDbAuthorization();

// Register password security (choose provider in config)
builder.Services.AddPasswordSecurity(builder.Configuration);

// Optional: Register SSO authentication
// builder.Services.AddSSOAuthentications(builder.Configuration);

builder.Services.AddControllers();

var app = builder.Build();

// Add authentication middleware (must be before authorization)
app.UseMiddleware<AuthenticationMiddleware>();

// Add authorization middleware
app.UseMiddleware<AuthorizationMiddleware>();

app.MapControllers();
app.Run();
```

## Step 5: Create Your First Protected Controller

```csharp
using Microsoft.AspNetCore.Mvc;
using Sindika.AspNet.Authentication.Attributes;
using Sindika.AspNet.Authentication.Interfaces;

namespace MyApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Page(name: "Products", description: "Product Management", isMenu: true)]
    public class ProductsController : ControllerBase
    {
        private readonly IJwtService _jwtService;

        public ProductsController(IJwtService jwtService)
        {
            _jwtService = jwtService;
        }

        /// <summary>
        /// Public endpoint - no authentication required
        /// </summary>
        [HttpGet("catalog")]
        [PublicScope]
        public IActionResult GetCatalog()
        {
            return Ok(new { message = "Public catalog data" });
        }

        /// <summary>
        /// Protected endpoint - authentication required
        /// </summary>
        [HttpGet("my-products")]
        [ProtectedScope]
        public IActionResult GetMyProducts()
        {
            var userId = User.FindFirst("sub")?.Value;
            return Ok(new { message = $"Products for user {userId}" });
        }

        /// <summary>
        /// Private endpoint - authentication + role-based authorization
        /// </summary>
        [HttpGet]
        [PrivateScope]
        [Event("view")]
        public IActionResult GetAllProducts()
        {
            return Ok(new { message = "All products (admin view)" });
        }

        /// <summary>
        /// Private endpoint with insert permission
        /// </summary>
        [HttpPost]
        [PrivateScope]
        [Event("insert")]
        public IActionResult CreateProduct([FromBody] object product)
        {
            return Ok(new { message = "Product created" });
        }

        /// <summary>
        /// Private endpoint with update permission
        /// </summary>
        [HttpPut("{id}")]
        [PrivateScope]
        [Event("update")]
        public IActionResult UpdateProduct(Guid id, [FromBody] object product)
        {
            return Ok(new { message = $"Product {id} updated" });
        }

        /// <summary>
        /// Private endpoint with delete permission
        /// </summary>
        [HttpDelete("{id}")]
        [PrivateScope]
        [Event("delete")]
        public IActionResult DeleteProduct(Guid id)
        {
            return Ok(new { message = $"Product {id} deleted" });
        }
    }
}
```

## Step 6: Create Database Migrations

Generate and apply EF Core migrations:

```bash
# Create migration
dotnet ef migrations add InitialCreate

# Apply migration
dotnet ef database update
```

## Step 7: Initialize Role Permissions in Redis

After setting up roles and profiles in the database, synchronize the cache:

```csharp
using Sindika.AspNet.Authentication.Interfaces;

public class AdminController : ControllerBase
{
    private readonly ISynchronizeCache _syncCache;

    public AdminController(ISynchronizeCache syncCache)
    {
        _syncCache = syncCache;
    }

    [HttpPost("sync-permissions")]
    [PrivateScope]
    [Event("update")]
    public async Task<IActionResult> SyncPermissions()
    {
        // Clear existing cache
        await _syncCache.ClearKeys();

        // Regenerate all role permission keys
        await _syncCache.GenerateRoleKeys();

        return Ok(new { message = "Permissions synchronized" });
    }
}
```

## Making Authenticated Requests

When calling protected or private endpoints, include the JWT token and (for private endpoints) the active role:

```http
GET /api/products HTTP/1.1
Host: localhost:5000
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
X-Role-Active: ADMIN
```

### Required Headers

| Header          | Required For       | Description                              |
| --------------- | ------------------ | ---------------------------------------- |
| `Authorization` | Protected, Private | JWT bearer token                         |
| `X-Role-Active` | Private            | Active role code for permission checking |

## Understanding Scope Levels

| Scope            | Authentication  | Authorization   | Use Case                         |
| ---------------- | --------------- | --------------- | -------------------------------- |
| `PublicScope`    | ❌ Not required | ❌ Not required | Public APIs, health checks       |
| `ProtectedScope` | ✅ Required     | ❌ Not required | User-specific data               |
| `PrivateScope`   | ✅ Required     | ✅ Required     | Admin functions, CRUD operations |

## Next Steps

- [AuthContext and Entities](02-auth-context.md) - Learn about the data model
- [Attributes Reference](03-attributes.md) - Detailed attribute documentation
- [Middlewares](04-middlewares.md) - Understand the authentication flow
- [Configuration Reference](14-configuration.md) - Complete configuration options
