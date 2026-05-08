# Sindika.AspNet.Connection - Citus

## Overview

The Citus module provides connection management for Citus distributed PostgreSQL databases in ASP.NET Core applications. Citus extends PostgreSQL with distributed data storage and query capabilities, and this module follows the same patterns as the standard PostgreSQL module.

## Namespace

```csharp
using Sindika.AspNet.Connection.Citus;
```

## Components

| Class                    | Description                              |
| ------------------------ | ---------------------------------------- |
| `CitusSettings`          | Configuration model for Citus connection |
| `CitusConnectionManager` | Connection lifecycle and validation      |
| `CitusHealthChecker`     | Database health monitoring               |
| `CitusSecret`            | Secret model extending `DatabaseSecret`  |

---

## Configuration

### appsettings.json

```json
{
  "CitusSettings": {
    "Host": "citus-coordinator.example.com",
    "Port": "5432",
    "Database": "mydb",
    "Username": "citus_admin",
    "Password": "password",
    "SSLMode": "Require",
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  }
}
```

### CitusSettings Properties

| Property   | Type   | Default | Description                |
| ---------- | ------ | ------- | -------------------------- |
| `Host`     | string | `""`    | Citus coordinator hostname |
| `Port`     | string | `""`    | Citus server port          |
| `Database` | string | `""`    | Database name              |
| `Username` | string | `""`    | Connection username        |
| `Password` | string | `""`    | Connection password        |
| `SSLMode`  | string | `""`    | SSL connection mode        |

### SSL Modes

| Mode         | Description                            |
| ------------ | -------------------------------------- |
| `Disable`    | No SSL                                 |
| `Prefer`     | Use SSL if available                   |
| `Require`    | Require SSL connection                 |
| `VerifyCA`   | Verify server certificate              |
| `VerifyFull` | Verify server certificate and hostname |

### Connection String Format

```
Server=hostname; Port=5432; Database=mydb; Username=citus_admin; Password=****; SSL Mode=Require
```

---

## Service Registration

> **Note:** The Citus module does not include a built-in extension method. Register services manually:

```csharp
using Sindika.AspNet.Connection.Citus;
using Sindika.AspNet.SecretManager.Manager;

var builder = WebApplication.CreateBuilder(args);

// Register Citus services manually
builder.Services.Configure<CitusSettings>(
    builder.Configuration.GetSection("CitusSettings"));
builder.Services.Configure<SecretManagerSettings<CitusSecret>>(
    builder.Configuration.GetSection("CitusSettings:SecretManager"));
builder.Services.AddSingleton<SecretManager<CitusSecret>>();
builder.Services.AddSingleton<CitusConnectionManager>();
builder.Services.AddSingleton<CitusHealthChecker>();

var app = builder.Build();
```

---

## Initialization

Fetch secrets and validate connection at startup:

```csharp
var app = builder.Build();

// Fetch secrets and validate settings
var citusManager = app.Services.GetRequiredService<CitusConnectionManager>();
await citusManager.FetchSecret();

// Optional: Run health check
var healthChecker = app.Services.GetRequiredService<CitusHealthChecker>();
await healthChecker.CheckCitusHealthAsync();

app.Run();
```

---

## CitusConnectionManager API

### Constructor

```csharp
public CitusConnectionManager(
    IOptions<CitusSettings> citusSettings,
    SecretManager<CitusSecret> secretManager,
    ILogger<CitusConnectionManager> logger)
```

### FetchSecret

Fetch credentials from secret provider and validate settings:

```csharp
public async Task FetchSecret()
```

**Behavior:**

- If no secret provider is configured, uses values from appsettings.json
- Validates all required settings after fetching
- Throws `ArgumentException` if validation fails

### GetConnectionString

Get the connection string for database connections:

```csharp
public string GetConnectionString()
```

**Returns:** Formatted PostgreSQL-compatible connection string for Citus.

---

## Settings Validation

| Setting    | Validation                |
| ---------- | ------------------------- |
| `Host`     | Required, cannot be empty |
| `Port`     | Required, must be 1-65535 |
| `Username` | Required, cannot be empty |
| `Password` | Required, cannot be empty |
| `Database` | Required, cannot be empty |

---

## Health Checking

### CitusHealthChecker

Verifies database connectivity by executing a simple query:

```csharp
public async Task CheckCitusHealthAsync()
{
    var connectionString = _citusConnectionManager.GetConnectionString();

    using (var connection = new NpgsqlConnection(connectionString))
    {
        await connection.OpenAsync();

        using (var command = new NpgsqlCommand("SELECT 1", connection))
        {
            await command.ExecuteScalarAsync();
        }
    }

    _logger.LogInformation("Citus ping successful: {TotalMilliseconds} ms",
        stopwatch.Elapsed.TotalMilliseconds);
}
```

---

## Usage Examples

### With Entity Framework Core

```csharp
// Program.cs
using Sindika.AspNet.Connection.Citus;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register Citus connection manager
builder.Services.Configure<CitusSettings>(
    builder.Configuration.GetSection("CitusSettings"));
builder.Services.AddSingleton<SecretManager<CitusSecret>>();
builder.Services.AddSingleton<CitusConnectionManager>();

// Build service provider to get connection string
var serviceProvider = builder.Services.BuildServiceProvider();
var citusManager = serviceProvider.GetRequiredService<CitusConnectionManager>();
await citusManager.FetchSecret();

// Register DbContext with connection string
builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseNpgsql(citusManager.GetConnectionString()));

var app = builder.Build();
app.Run();
```

### Distributed Table Operations

```csharp
public class CitusRepository
{
    private readonly CitusConnectionManager _connectionManager;

    public CitusRepository(CitusConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task CreateDistributedTableAsync(string tableName, string distributionColumn)
    {
        var connectionString = _connectionManager.GetConnectionString();

        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        // Create the table first, then distribute it
        var distributeCommand = $"SELECT create_distributed_table('{tableName}', '{distributionColumn}')";

        using var command = new NpgsqlCommand(distributeCommand, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<int> GetShardCountAsync(string tableName)
    {
        var connectionString = _connectionManager.GetConnectionString();

        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        var query = @"
            SELECT count(*)
            FROM citus_shards
            WHERE table_name = @tableName::regclass";

        using var command = new NpgsqlCommand(query, connection);
        command.Parameters.AddWithValue("tableName", tableName);

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }
}
```

### Direct Data Access

```csharp
public class DataService
{
    private readonly CitusConnectionManager _connectionManager;
    private readonly ILogger<DataService> _logger;

    public DataService(
        CitusConnectionManager connectionManager,
        ILogger<DataService> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public async Task<List<Order>> GetOrdersByTenantAsync(string tenantId)
    {
        var connectionString = _connectionManager.GetConnectionString();
        var orders = new List<Order>();

        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        // Query distributed table - Citus routes to correct shard based on tenant_id
        using var command = new NpgsqlCommand(
            "SELECT id, tenant_id, amount FROM orders WHERE tenant_id = @tenantId",
            connection);
        command.Parameters.AddWithValue("tenantId", tenantId);

        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            orders.Add(new Order
            {
                Id = reader.GetInt64(0),
                TenantId = reader.GetString(1),
                Amount = reader.GetDecimal(2)
            });
        }

        return orders;
    }

    public async Task InsertOrderAsync(Order order)
    {
        var connectionString = _connectionManager.GetConnectionString();

        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        using var command = new NpgsqlCommand(
            "INSERT INTO orders (tenant_id, amount) VALUES (@tenantId, @amount)",
            connection);
        command.Parameters.AddWithValue("tenantId", order.TenantId);
        command.Parameters.AddWithValue("amount", order.Amount);

        await command.ExecuteNonQueryAsync();
    }
}
```

---

## Citus-Specific Features

### Multi-Tenant Architecture

Citus excels at multi-tenant workloads. Design your schema with a tenant/customer ID column:

```sql
-- Create table
CREATE TABLE orders (
    id BIGSERIAL,
    tenant_id TEXT NOT NULL,
    amount DECIMAL(10,2),
    created_at TIMESTAMPTZ DEFAULT NOW(),
    PRIMARY KEY (tenant_id, id)
);

-- Distribute by tenant_id
SELECT create_distributed_table('orders', 'tenant_id');
```

### Co-Location

For efficient joins, co-locate related tables:

```csharp
public async Task SetupColocatedTablesAsync()
{
    var connectionString = _connectionManager.GetConnectionString();

    using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    // Distribute and co-locate tables
    using var command = new NpgsqlCommand(@"
        SELECT create_distributed_table('orders', 'tenant_id');
        SELECT create_distributed_table('order_items', 'tenant_id',
            colocate_with => 'orders');
    ", connection);

    await command.ExecuteNonQueryAsync();
}
```

---

## Complete Example

```csharp
// Program.cs
using Sindika.AspNet.Connection.Citus;
using Sindika.AspNet.SecretManager.Manager;

var builder = WebApplication.CreateBuilder(args);

// Add Citus services
builder.Services.Configure<CitusSettings>(
    builder.Configuration.GetSection("CitusSettings"));
builder.Services.AddSingleton<SecretManager<CitusSecret>>();
builder.Services.AddSingleton<CitusConnectionManager>();
builder.Services.AddSingleton<CitusHealthChecker>();
builder.Services.AddScoped<DataService>();

var app = builder.Build();

// Initialize Citus
var citusManager = app.Services.GetRequiredService<CitusConnectionManager>();
await citusManager.FetchSecret();

// Verify connection
var healthChecker = app.Services.GetRequiredService<CitusHealthChecker>();
await healthChecker.CheckCitusHealthAsync();

app.MapGet("/tenants/{tenantId}/orders", async (
    string tenantId,
    DataService dataService) =>
{
    var orders = await dataService.GetOrdersByTenantAsync(tenantId);
    return Results.Ok(orders);
});

app.Run();
```

---

## Comparison with PostgreSQL Module

| Feature               | PostgreSQL      | Citus      |
| --------------------- | --------------- | ---------- |
| Connection String     | Compatible      | Compatible |
| Driver                | Npgsql          | Npgsql     |
| Distributed Tables    | ❌              | ✅         |
| Multi-Tenant Sharding | ❌              | ✅         |
| Extension Method      | `AddPostgresql` | Manual     |

Both modules use the same Npgsql driver and connection string format, making migration between them straightforward.

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [PostgreSQL](./04-postgresql.md) - Standard PostgreSQL module
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Health monitoring
