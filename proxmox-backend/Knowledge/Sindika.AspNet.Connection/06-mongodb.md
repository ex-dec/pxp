# Sindika.AspNet.Connection - MongoDB

## Overview

The MongoDB module provides connection management for MongoDB NoSQL databases in ASP.NET Core applications. It supports TLS connections, secret management, and provides `IMongoClient` and `IMongoDatabase` access.

## Namespace

```csharp
using Sindika.AspNet.Connection.MongoDb;
```

## Components

| Class                      | Description                                                        |
| -------------------------- | ------------------------------------------------------------------ |
| `MongoDbSettings`          | Configuration model for MongoDB connection                         |
| `MongoDbConnectionManager` | Connection lifecycle with `IMongoClient`/`IMongoDatabase` provider |
| `MongoDbHealthChecker`     | Database health monitoring                                         |
| `MongoDbSecret`            | Secret model extending `DatabaseSecret`                            |

---

## Configuration

### appsettings.json

```json
{
  "MongoDbSettings": {
    "Host": "localhost",
    "Port": 27017,
    "Database": "mydb",
    "Username": "",
    "Password": "",
    "UseTls": false,
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  }
}
```

### MongoDbSettings Properties

| Property   | Type   | Default | Description               |
| ---------- | ------ | ------- | ------------------------- |
| `Host`     | string | `""`    | MongoDB server hostname   |
| `Port`     | int    | `27017` | MongoDB server port       |
| `Database` | string | `""`    | Database name             |
| `Username` | string | `""`    | Connection username       |
| `Password` | string | `""`    | Connection password       |
| `UseTls`   | bool   | `false` | Enable TLS/SSL connection |

### Connection String Format

**Standard Connection:**

```
mongodb://username:password@hostname:port/?authMechanism=SCRAM-SHA-1
```

**TLS Connection:**

```
mongodb+srv://username:password@hostname:port/?authMechanism=SCRAM-SHA-1
```

---

## Service Registration

Register MongoDB services in `Program.cs`:

```csharp
using Sindika.AspNet.Connection.Mqtt;  // Note: Extension is in Mqtt namespace

var builder = WebApplication.CreateBuilder(args);

// Register MongoDB services
builder.Services.AddMongoDb(builder.Configuration);

var app = builder.Build();
```

### Registered Services

| Service                    | Lifetime  | Description           |
| -------------------------- | --------- | --------------------- |
| `MongoDbSettings`          | Options   | Configuration binding |
| `MongoDbConnectionManager` | Singleton | Connection management |
| `MongoDbHealthChecker`     | Singleton | Health checking       |

---

## Initialization

Fetch secrets and establish connection at startup:

```csharp
var app = builder.Build();

// Fetch secrets and create connection
var mongoManager = app.Services.GetRequiredService<MongoDbConnectionManager>();
await mongoManager.FetchSecret();

// Optional: Run health check
var healthChecker = app.Services.GetRequiredService<MongoDbHealthChecker>();
var isHealthy = await healthChecker.CheckMongoDbHealthAsync();

app.Run();
```

---

## MongoDbConnectionManager API

### Constructor

```csharp
public MongoDbConnectionManager(
    IOptions<MongoDbSettings> options,
    SecretManager<MongoDbSecret> secretManager,
    ILogger<MongoDbConnectionManager> logger)
```

### FetchSecret

Fetch credentials, validate settings, and create the MongoDB client:

```csharp
public async Task FetchSecret()
```

**Behavior:**

- Fetches credentials from secret provider (if configured)
- Builds connection string
- Creates `MongoClient` instance
- Gets database reference

### GetClient

Get the MongoDB client:

```csharp
public IMongoClient GetClient()
```

**Throws:** `InvalidOperationException` if `FetchSecret()` has not been called.

### GetDatabase

Get the database reference:

```csharp
public IMongoDatabase GetDatabase()
```

**Throws:** `InvalidOperationException` if `FetchSecret()` has not been called.

---

## Health Checking

### MongoDbHealthChecker

Verifies database connectivity using the ping command:

```csharp
public async Task<bool> CheckMongoDbHealthAsync()
{
    var database = _connectionManager.GetDatabase();
    var command = new BsonDocument("ping", 1);
    var response = await database.RunCommandAsync<BsonDocument>(command);

    _logger.LogInformation("MongoDB health check successful: {Response}", response);
    return true;
}
```

**Returns:** `true` if healthy, `false` if check fails.

---

## Usage Examples

### Basic CRUD Operations

```csharp
public class UserRepository
{
    private readonly IMongoCollection<User> _users;

    public UserRepository(MongoDbConnectionManager connectionManager)
    {
        var database = connectionManager.GetDatabase();
        _users = database.GetCollection<User>("users");
    }

    public async Task<List<User>> GetAllAsync()
    {
        return await _users.Find(_ => true).ToListAsync();
    }

    public async Task<User?> GetByIdAsync(string id)
    {
        var filter = Builders<User>.Filter.Eq(u => u.Id, id);
        return await _users.Find(filter).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(User user)
    {
        await _users.InsertOneAsync(user);
    }

    public async Task UpdateAsync(string id, User user)
    {
        var filter = Builders<User>.Filter.Eq(u => u.Id, id);
        await _users.ReplaceOneAsync(filter, user);
    }

    public async Task DeleteAsync(string id)
    {
        var filter = Builders<User>.Filter.Eq(u => u.Id, id);
        await _users.DeleteOneAsync(filter);
    }
}
```

### Using IMongoClient for Multiple Databases

```csharp
public class MultiDatabaseService
{
    private readonly IMongoClient _client;

    public MultiDatabaseService(MongoDbConnectionManager connectionManager)
    {
        _client = connectionManager.GetClient();
    }

    public IMongoDatabase GetDatabase(string databaseName)
    {
        return _client.GetDatabase(databaseName);
    }

    public async Task<List<string>> ListDatabasesAsync()
    {
        var databases = await _client.ListDatabaseNamesAsync();
        return await databases.ToListAsync();
    }
}
```

### Aggregation Pipeline

```csharp
public class AnalyticsService
{
    private readonly IMongoCollection<Order> _orders;

    public AnalyticsService(MongoDbConnectionManager connectionManager)
    {
        var database = connectionManager.GetDatabase();
        _orders = database.GetCollection<Order>("orders");
    }

    public async Task<List<OrderSummary>> GetOrderSummaryByStatusAsync()
    {
        var pipeline = new[]
        {
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", "$status" },
                { "count", new BsonDocument("$sum", 1) },
                { "totalAmount", new BsonDocument("$sum", "$amount") }
            })
        };

        return await _orders.Aggregate<OrderSummary>(pipeline).ToListAsync();
    }
}
```

### With Generic Repository Pattern

```csharp
public interface IMongoRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(string id);
    Task CreateAsync(T entity);
    Task UpdateAsync(string id, T entity);
    Task DeleteAsync(string id);
}

public class MongoRepository<T> : IMongoRepository<T> where T : class
{
    private readonly IMongoCollection<T> _collection;

    public MongoRepository(MongoDbConnectionManager connectionManager, string collectionName)
    {
        var database = connectionManager.GetDatabase();
        _collection = database.GetCollection<T>(collectionName);
    }

    public async Task<List<T>> GetAllAsync()
    {
        return await _collection.Find(_ => true).ToListAsync();
    }

    public async Task<T?> GetByIdAsync(string id)
    {
        var filter = Builders<T>.Filter.Eq("_id", ObjectId.Parse(id));
        return await _collection.Find(filter).FirstOrDefaultAsync();
    }

    public async Task CreateAsync(T entity)
    {
        await _collection.InsertOneAsync(entity);
    }

    public async Task UpdateAsync(string id, T entity)
    {
        var filter = Builders<T>.Filter.Eq("_id", ObjectId.Parse(id));
        await _collection.ReplaceOneAsync(filter, entity);
    }

    public async Task DeleteAsync(string id)
    {
        var filter = Builders<T>.Filter.Eq("_id", ObjectId.Parse(id));
        await _collection.DeleteOneAsync(filter);
    }
}
```

---

## Complete Example

```csharp
// Program.cs
using Sindika.AspNet.Connection.Mqtt;
using Sindika.AspNet.Connection.MongoDb;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Add MongoDB services
builder.Services.AddMongoDb(builder.Configuration);
builder.Services.AddScoped<UserRepository>();

var app = builder.Build();

// Initialize MongoDB
var mongoManager = app.Services.GetRequiredService<MongoDbConnectionManager>();
await mongoManager.FetchSecret();

// Verify connection
var healthChecker = app.Services.GetRequiredService<MongoDbHealthChecker>();
var isHealthy = await healthChecker.CheckMongoDbHealthAsync();

if (!isHealthy)
{
    app.Logger.LogError("MongoDB is not healthy!");
}

app.MapGet("/users", async (UserRepository repo) =>
{
    return await repo.GetAllAsync();
});

app.MapGet("/users/{id}", async (string id, UserRepository repo) =>
{
    var user = await repo.GetByIdAsync(id);
    return user != null ? Results.Ok(user) : Results.NotFound();
});

app.MapPost("/users", async (User user, UserRepository repo) =>
{
    await repo.CreateAsync(user);
    return Results.Created($"/users/{user.Id}", user);
});

app.Run();
```

---

## Entity Model Example

```csharp
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

public class User
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonElement("name")]
    public string Name { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

---

## TLS Configuration

For TLS connections to MongoDB Atlas or secure clusters:

```json
{
  "MongoDbSettings": {
    "Host": "cluster0.mongodb.net",
    "Port": 27017,
    "Database": "mydb",
    "Username": "admin",
    "Password": "password",
    "UseTls": true
  }
}
```

When `UseTls` is `true`, the connection string uses `mongodb+srv://` protocol.

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Health monitoring
- [Best Practices](./13-best-practices.md) - Usage guidelines
