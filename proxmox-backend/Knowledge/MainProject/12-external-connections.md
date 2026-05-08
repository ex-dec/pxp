# External Connections

## Introduction

The boilerplate connects to several external services: PostgreSQL (primary database), Redis (caching), RabbitMQ (messaging, optional), and object storage (MinIO/S3). All connections are managed through `Sindika.AspNet.Connection` library managers that handle secret resolution, health checking, and connection pooling.

---

## Connection Managers

| Manager                       | Library                     | Purpose                       |
| ----------------------------- | --------------------------- | ----------------------------- |
| `PostgresqlConnectionManager` | `Sindika.AspNet.Connection` | PostgreSQL connection strings |
| `RedisConnectionManager`      | `Sindika.AspNet.Connection` | Redis connection multiplexer  |
| `RabbitMQConnectionManager`   | `Sindika.AspNet.Connection` | RabbitMQ client connection    |

---

## PostgreSQL

### Registration

```csharp
builder.Services.AddPostgreSqlService(builder.Configuration);
```

### DbContext Configuration

```csharp
builder.Services.AddDbContextFactory<Context>(
    (serviceProvider, options) =>
    {
        var connectionService = serviceProvider
            .GetRequiredService<PostgresqlConnectionManager>();
        var connectionString = connectionService.GetConnectionString();
        options.UseNpgsql(connectionString);
    }
);
```

### Configuration

```json
{
  "DatabaseSettings": {
    "PostgreSql": {
      "Host": "localhost",
      "Port": "5432",
      "Database": "myapp_dev",
      "Username": "postgres",
      "Password": "postgres",
      "MinPoolSize": 5,
      "MaxPoolSize": 50,
      "ConnectionTimeout": 30
    }
  }
}
```

### Health Check

```csharp
var postgresService = scope.ServiceProvider
    .GetRequiredService<PostgresqlConnectionManager>();
postgresService.GetConnectionString();
healthChecker.RunCheck("PostgreSQL", () => postgresService.HealthCheck());
```

---

## Redis

### Registration

```csharp
builder.Services.AddRedisService(builder.Configuration);
```

### Configuration

```json
{
  "DatabaseSettings": {
    "Redis": {
      "Server": "localhost",
      "Port": "6379",
      "Password": "",
      "Database": "0",
      "Ssl": false
    }
  }
}
```

### Usage

Redis is used for:

1. **Role-permission caching** — The `AuthorizationMiddleware` checks Redis for role access grants
2. **Cache synchronization** — `ISynchronizeCache` regenerates role caches after seeding or role updates
3. **General caching** — Via `ICacheService` for custom caching needs

### Health Check

```csharp
var redisService = scope.ServiceProvider
    .GetRequiredService<RedisConnectionManager>();
redisService.GetConnectionString();
healthChecker.RunCheck("Redis", () => redisService.HealthCheck());
```

---

## RabbitMQ (Optional)

RabbitMQ integration is included but commented out by default in `Program.cs`:

### Registration

```csharp
// Uncomment to enable:
// builder.Services.AddRabbitMQClient(builder.Configuration);
```

### Configuration

```json
{
  "DatabaseSettings": {
    "RabbitMq": {
      "Host": "{{ DatabaseSettings__RabbitMq__Host }}",
      "Port": "{{ DatabaseSettings__RabbitMq__Port }}",
      "Username": "{{ DatabaseSettings__RabbitMq__Username }}",
      "Password": "{{ DatabaseSettings__RabbitMq__Password }}",
      "VirtualHost": "{{ DatabaseSettings__RabbitMq__VirtualHost }}"
    }
  }
}
```

### Health Check

```csharp
// var rabbitMQService = scope.ServiceProvider
//     .GetRequiredService<RabbitMQConnectionManager>();
// rabbitMQService.GetConnectionString();
// healthChecker.RunCheck("RabbitMQ", () => rabbitMQService.HealthCheck());
```

---

## Object Storage (MinIO / S3-Compatible)

### Registration

```csharp
builder.Services.AddStorageService(builder.Configuration);
```

### Configuration

The `StorageSettings` section supports multiple providers. The `ActiveProvider` key determines which one is used:

```json
{
  "StorageSettings": {
    "ActiveProvider": "MinIO",
    "MinIO": {
      "Endpoint": "localhost",
      "Port": "9000",
      "AccessKey": "minioadmin",
      "SecretKey": "minioadmin",
      "BucketName": "my-bucket",
      "UseSSL": false
    }
  }
}
```

### Supported Providers

| Provider            | Key in Config        | Description                 |
| ------------------- | -------------------- | --------------------------- |
| MinIO               | `MinIO`              | Self-hosted S3-compatible   |
| DigitalOcean Spaces | `DigitalOceanSpaces` | Cloud object storage        |
| Wasabi              | `Wasabi`             | S3-compatible cloud storage |
| Google Cloud        | `GoogleCloud`        | GCP Cloud Storage           |
| Azure Blob          | `AzureBlob`          | Azure Blob Storage          |

### Usage via `IStorageService`

```csharp
// Upload
await _storageService.UploadFile(filePath, stream);

// Download
var stream = await _storageService.GetFile(filePath);
```

### Health Check

```csharp
var storageService = scope.ServiceProvider
    .GetRequiredService<IStorageSecretService>();
storageService.GetConnectionString();
healthChecker.RunCheck("Storage", () => storageService.HealthCheck());
```

---

## Health Check Helper

The `HealthCheckHelper` (in `Common/Helpers/`) validates service connectivity at startup with retry logic:

```csharp
public class HealthCheckHelper
{
    private readonly ILogger _logger;

    public HealthCheckHelper(ILogger logger)
    {
        _logger = logger;
    }

    public void RunCheck(string serviceName, Func<bool> checkAction,
        int maxRetries = 3, int delayMs = 2000)
    {
        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                if (checkAction())
                {
                    _logger.LogInformation("{Service} health check passed", serviceName);
                    return;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "{Service} health check failed (attempt {Attempt}/{Max})",
                    serviceName, i + 1, maxRetries);
                Thread.Sleep(delayMs);
            }
        }
        _logger.LogError("{Service} health check failed after {Max} attempts",
            serviceName, maxRetries);
    }
}
```

### Startup Health Check Sequence

```csharp
var logger = app.Services.GetRequiredService<ILogger<Program>>();
var healthChecker = new HealthCheckHelper(logger);

using var scope = app.Services.CreateScope();

// 1. Redis
var redis = scope.ServiceProvider.GetRequiredService<RedisConnectionManager>();
redis.GetConnectionString();
healthChecker.RunCheck("Redis", () => redis.HealthCheck());

// 2. PostgreSQL
var postgres = scope.ServiceProvider.GetRequiredService<PostgresqlConnectionManager>();
postgres.GetConnectionString();
healthChecker.RunCheck("PostgreSQL", () => postgres.HealthCheck());

// 3. Storage
var storage = scope.ServiceProvider.GetRequiredService<IStorageSecretService>();
storage.GetConnectionString();
healthChecker.RunCheck("Storage", () => storage.HealthCheck());

// 4. JWT
var jwt = scope.ServiceProvider.GetRequiredService<IJwtService>();
healthChecker.RunCheck("JWT", () => jwt.HealthCheck());

// 5. SSO
var sso = scope.ServiceProvider.GetRequiredService<ISSOService>();
healthChecker.RunCheck("SSO", () => sso.HealthCheck());
```

---

## Secret Resolution Flow

At application startup, external service connections resolve secrets in this order:

1. **Configuration** — Read from `appsettings.json` / `appsettings.Development.json`
2. **Environment Variables** — Override configuration values
3. **Vault (if configured)** — `Sindika.AspNet.SecretManager` fetches secrets from HashiCorp Vault
4. **Connection Manager** — Builds the final connection string

The `GetConnectionString()` method on each connection manager triggers the full resolution chain and caches the result.
