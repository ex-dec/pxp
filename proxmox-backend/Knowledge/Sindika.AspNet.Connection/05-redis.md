# Sindika.AspNet.Connection - Redis

## Overview

The Redis module provides connection management for Redis in-memory data stores in ASP.NET Core applications. It supports connection pooling, secret management, and provides `IConnectionMultiplexer` for StackExchange.Redis operations.

## Namespace

```csharp
using Sindika.AspNet.Connection.Redis;
```

## Components

| Class                    | Description                                                |
| ------------------------ | ---------------------------------------------------------- |
| `RedisSettings`          | Configuration model for Redis connection                   |
| `RedisConnectionManager` | Connection lifecycle and `IConnectionMultiplexer` provider |
| `RedisConnectionService` | Wrapper service for connection access                      |
| `RedisHealthChecker`     | Connection health monitoring                               |
| `RedisSecret`            | Secret model with custom `FromDictionary` implementation   |

---

## Configuration

### appsettings.json

```json
{
  "RedisSettings": {
    "Host": "localhost",
    "Port": 6379,
    "Password": "",
    "DefaultDatabase": 0,
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  }
}
```

### RedisSettings Properties

| Property          | Type    | Default  | Description                    |
| ----------------- | ------- | -------- | ------------------------------ |
| `Host`            | string  | required | Redis server hostname          |
| `Port`            | int     | -        | Redis server port              |
| `Password`        | string? | null     | Connection password (optional) |
| `DefaultDatabase` | int     | -        | Default database index         |

---

## Service Registration

Register Redis services in `Program.cs`:

```csharp
using Sindika.AspNet.Connection.Redis;

var builder = WebApplication.CreateBuilder(args);

// Register Redis services
builder.Services.AddRedis(builder.Configuration);

var app = builder.Build();
```

### Registered Services

| Service                      | Lifetime  | Description                |
| ---------------------------- | --------- | -------------------------- |
| `RedisSettings`              | Options   | Configuration binding      |
| `SecretManager<RedisSecret>` | Singleton | Secret management          |
| `RedisConnectionManager`     | Singleton | Connection management      |
| `RedisConnectionService`     | Singleton | Connection service wrapper |
| `RedisHealthChecker`         | Singleton | Health checking            |
| `IConnectionMultiplexer`     | Singleton | Redis connection interface |

> **Note:** The `IConnectionMultiplexer` is registered via factory, using `RedisConnectionService.GetConnection()`.

---

## Initialization

Fetch secrets and validate connection at startup:

```csharp
var app = builder.Build();

// Fetch secrets and validate settings
var redisManager = app.Services.GetRequiredService<RedisConnectionManager>();
await redisManager.FetchSecret();

// Optional: Run health check
var healthChecker = app.Services.GetRequiredService<RedisHealthChecker>();
await healthChecker.CheckRedisHealthAsync();

app.Run();
```

---

## RedisConnectionManager API

### Constructor

```csharp
public RedisConnectionManager(
    IOptions<RedisSettings> redisSettings,
    SecretManager<RedisSecret> secretManager,
    ILogger<RedisConnectionManager> logger)
```

### FetchSecret

Fetch password from secret provider and validate settings:

```csharp
public async Task FetchSecret()
```

### GetConnection

Get or create the Redis connection multiplexer:

```csharp
public IConnectionMultiplexer GetConnection()
```

**Connection Configuration:**

- `EndPoints`: `{Host}:{Port}`
- `Password`: From settings (if configured)
- `DefaultDatabase`: From settings
- `AbortOnConnectFail`: `true`

**Exceptions:**

- `InvalidOperationException`: Failed to connect to Redis
- `TimeoutException`: Connection timed out

---

## RedisConnectionService

A wrapper service that provides connection access:

```csharp
public class RedisConnectionService
{
    public IConnectionMultiplexer GetConnection()
    {
        return _redisConnectionManager.GetConnection();
    }
}
```

---

## Settings Validation

| Setting | Validation                |
| ------- | ------------------------- |
| `Host`  | Required, cannot be empty |
| `Port`  | Required, must be 1-65535 |

---

## Health Checking

### RedisHealthChecker

Verifies Redis connectivity using the PING command:

```csharp
public async Task CheckRedisHealthAsync()
{
    var pingResult = await _database.PingAsync();
    _logger.LogInformation("Redis ping successful: {TotalMilliseconds} ms",
        pingResult.TotalMilliseconds);
}
```

**Usage:**

```csharp
var healthChecker = app.Services.GetRequiredService<RedisHealthChecker>();
await healthChecker.CheckRedisHealthAsync();
```

---

## RedisSecret

The Redis secret class implements `ISecrets` with custom password handling:

```csharp
public class RedisSecret : ISecrets
{
    public string Password { get; set; } = string.Empty;

    public void FromDictionary(IDictionary<string, object> dictionary)
    {
        if (dictionary.TryGetValue(nameof(Password), out var passwordObj))
        {
            Password = Convert.ToString(passwordObj) ?? string.Empty;
        }
    }

    public void Validate()
    {
        if (string.IsNullOrEmpty(Password))
            throw new ArgumentException("Password cannot be empty");
    }
}
```

---

## Usage Examples

### Using IConnectionMultiplexer (Recommended)

```csharp
public class CacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _database;

    public CacheService(IConnectionMultiplexer redis)
    {
        _redis = redis;
        _database = _redis.GetDatabase();
    }

    public async Task<string?> GetAsync(string key)
    {
        return await _database.StringGetAsync(key);
    }

    public async Task SetAsync(string key, string value, TimeSpan? expiry = null)
    {
        await _database.StringSetAsync(key, value, expiry);
    }

    public async Task<bool> DeleteAsync(string key)
    {
        return await _database.KeyDeleteAsync(key);
    }
}
```

### Using RedisConnectionService

```csharp
public class SessionService
{
    private readonly RedisConnectionService _redisService;

    public SessionService(RedisConnectionService redisService)
    {
        _redisService = redisService;
    }

    public async Task<string?> GetSessionAsync(string sessionId)
    {
        var connection = _redisService.GetConnection();
        var database = connection.GetDatabase();
        return await database.StringGetAsync($"session:{sessionId}");
    }
}
```

### Using RedisConnectionManager Directly

```csharp
public class DataStore
{
    private readonly RedisConnectionManager _connectionManager;
    private IDatabase? _database;

    public DataStore(RedisConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    private IDatabase GetDatabase()
    {
        if (_database == null)
        {
            var connection = _connectionManager.GetConnection();
            _database = connection.GetDatabase();
        }
        return _database;
    }

    public async Task<Dictionary<string, string>> GetHashAsync(string key)
    {
        var db = GetDatabase();
        var entries = await db.HashGetAllAsync(key);
        return entries.ToDictionary(
            e => e.Name.ToString(),
            e => e.Value.ToString());
    }
}
```

### Distributed Caching with IDistributedCache

If you prefer using the standard `IDistributedCache` interface, you can register Redis as a distributed cache:

```csharp
// Program.cs
using Sindika.AspNet.Connection.Redis;

var builder = WebApplication.CreateBuilder(args);

// Register custom Redis services
builder.Services.AddRedis(builder.Configuration);

// Also register as IDistributedCache
builder.Services.AddStackExchangeRedisCache(options =>
{
    var sp = builder.Services.BuildServiceProvider();
    var manager = sp.GetRequiredService<RedisConnectionManager>();
    options.ConnectionMultiplexerFactory = () =>
    {
        return Task.FromResult(manager.GetConnection());
    };
});

var app = builder.Build();
```

---

## Complete Example

```csharp
// Program.cs
using Sindika.AspNet.Connection.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add Redis services
builder.Services.AddRedis(builder.Configuration);
builder.Services.AddScoped<CacheService>();

var app = builder.Build();

// Initialize Redis
var redisManager = app.Services.GetRequiredService<RedisConnectionManager>();
await redisManager.FetchSecret();

// Verify connection
var healthChecker = app.Services.GetRequiredService<RedisHealthChecker>();
await healthChecker.CheckRedisHealthAsync();

app.MapGet("/cache/{key}", async (string key, CacheService cache) =>
{
    var value = await cache.GetAsync(key);
    return value != null ? Results.Ok(value) : Results.NotFound();
});

app.MapPost("/cache/{key}", async (string key, string value, CacheService cache) =>
{
    await cache.SetAsync(key, value, TimeSpan.FromMinutes(30));
    return Results.Ok();
});

app.Run();
```

---

## Error Handling

The connection manager throws specific exceptions for different failures:

```csharp
try
{
    var connection = _connectionManager.GetConnection();
}
catch (InvalidOperationException ex)
{
    // Failed to connect to Redis
    _logger.LogError(ex, "Redis connection failed");
}
catch (TimeoutException ex)
{
    // Connection timed out
    _logger.LogError(ex, "Redis connection timed out");
}
```

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Health monitoring
- [Best Practices](./13-best-practices.md) - Usage guidelines
