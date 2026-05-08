# Sindika.AspNet.Connection - PostgreSQL

## Overview

The PostgreSQL module provides connection management for PostgreSQL databases in ASP.NET Core applications. It handles configuration, secret management, connection string generation, and health checking.

## Namespace

```csharp
using Sindika.AspNet.Connection.Postgresql;
```

## Components

| Class                         | Description                                   |
| ----------------------------- | --------------------------------------------- |
| `PostgresqlSettings`          | Configuration model for PostgreSQL connection |
| `PostgresqlConnectionManager` | Connection lifecycle and validation           |
| `PostgresqlHealthChecker`     | Database health monitoring                    |
| `PostgresqlSecret`            | Secret model extending `DatabaseSecret`       |

---

## Configuration

### appsettings.json

```json
{
  "PostgresqlSettings": {
    "Host": "localhost",
    "Port": "5432",
    "Database": "mydb",
    "Username": "postgres",
    "Password": "password",
    "SSLMode": "Prefer",
    "MaxPoolSize": "20",
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  }
}
```

### PostgresqlSettings Properties

| Property      | Type   | Default | Description                  |
| ------------- | ------ | ------- | ---------------------------- |
| `Host`        | string | `""`    | PostgreSQL server hostname   |
| `Port`        | string | `""`    | PostgreSQL server port       |
| `Database`    | string | `""`    | Database name                |
| `Username`    | string | `""`    | Connection username          |
| `Password`    | string | `""`    | Connection password          |
| `SSLMode`     | string | `""`    | SSL connection mode          |
| `MaxPoolSize` | string | `""`    | Maximum connection pool size |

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
Server=hostname; Port=5432; Database=mydb; Username=postgres; Password=****; SSL Mode=Prefer; MaxPoolSize=20
```

---

## Service Registration

Register PostgreSQL services in `Program.cs`:

```csharp
using Sindika.AspNet.Connection.Postgresql;

var builder = WebApplication.CreateBuilder(args);

// Register PostgreSQL services
builder.Services.AddPostgresql(builder.Configuration);

var app = builder.Build();
```

### Registered Services

| Service                           | Lifetime  | Description           |
| --------------------------------- | --------- | --------------------- |
| `PostgresqlSettings`              | Options   | Configuration binding |
| `SecretManager<PostgresqlSecret>` | Singleton | Secret management     |
| `PostgresqlConnectionManager`     | Singleton | Connection management |
| `PostgresqlHealthChecker`         | Singleton | Health checking       |

---

## Initialization

Fetch secrets and validate connection at startup:

```csharp
var app = builder.Build();

// Fetch secrets and validate settings
var postgresManager = app.Services.GetRequiredService<PostgresqlConnectionManager>();
await postgresManager.FetchSecret();

// Optional: Run health check
var healthChecker = app.Services.GetRequiredService<PostgresqlHealthChecker>();
await healthChecker.CheckPostgresqlHealthAsync();

app.Run();
```

---

## PostgresqlConnectionManager API

### Constructor

```csharp
public PostgresqlConnectionManager(
    IOptions<PostgresqlSettings> postgresqlSettings,
    SecretManager<PostgresqlSecret> secretManager,
    ILogger<PostgresqlConnectionManager> logger)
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

**Returns:** Formatted PostgreSQL connection string.

---

## Settings Validation

The following settings are validated:

| Setting       | Validation                |
| ------------- | ------------------------- |
| `Host`        | Required, cannot be empty |
| `Port`        | Required, must be 1-65535 |
| `Username`    | Required, cannot be empty |
| `Password`    | Required, cannot be empty |
| `Database`    | Required, cannot be empty |
| `MaxPoolSize` | Required, cannot be empty |

---

## Health Checking

### PostgresqlHealthChecker

Verifies database connectivity by executing a simple query:

```csharp
public async Task CheckPostgresqlHealthAsync()
{
    // Opens connection
    // Executes "SELECT 1"
    // Logs timing information
}
```

**Usage:**

```csharp
var healthChecker = app.Services.GetRequiredService<PostgresqlHealthChecker>();
await healthChecker.CheckPostgresqlHealthAsync();
```

---

## Usage Examples

### With Entity Framework Core

```csharp
// Program.cs
using Sindika.AspNet.Connection.Postgresql;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register PostgreSQL connection manager
builder.Services.AddPostgresql(builder.Configuration);

// Build service provider temporarily to get connection string
var serviceProvider = builder.Services.BuildServiceProvider();
var postgresManager = serviceProvider.GetRequiredService<PostgresqlConnectionManager>();
await postgresManager.FetchSecret();

// Register DbContext with connection string
builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseNpgsql(postgresManager.GetConnectionString()));

var app = builder.Build();
app.Run();
```

### With Direct Npgsql Connection

```csharp
public class DataService
{
    private readonly PostgresqlConnectionManager _connectionManager;
    private readonly ILogger<DataService> _logger;

    public DataService(
        PostgresqlConnectionManager connectionManager,
        ILogger<DataService> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public async Task<List<User>> GetUsersAsync()
    {
        var connectionString = _connectionManager.GetConnectionString();
        var users = new List<User>();

        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        using var command = new NpgsqlCommand("SELECT id, name FROM users", connection);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            users.Add(new User
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return users;
    }
}
```

### Registering DbContext with Factory Pattern

```csharp
// Program.cs
builder.Services.AddDbContext<MyDbContext>((serviceProvider, options) =>
{
    var connectionManager = serviceProvider.GetRequiredService<PostgresqlConnectionManager>();
    options.UseNpgsql(connectionManager.GetConnectionString());
});
```

---

## Complete Example

```csharp
// Program.cs
using Sindika.AspNet.Connection.Postgresql;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add PostgreSQL services
builder.Services.AddPostgresql(builder.Configuration);

var app = builder.Build();

// Initialize PostgreSQL
var postgresManager = app.Services.GetRequiredService<PostgresqlConnectionManager>();
await postgresManager.FetchSecret();

// Verify connection
var healthChecker = app.Services.GetRequiredService<PostgresqlHealthChecker>();
await healthChecker.CheckPostgresqlHealthAsync();

// Get connection string for other uses
var connectionString = postgresManager.GetConnectionString();
app.Logger.LogInformation("PostgreSQL ready");

app.Run();
```

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Citus](./10-citus.md) - Distributed PostgreSQL
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Health monitoring
