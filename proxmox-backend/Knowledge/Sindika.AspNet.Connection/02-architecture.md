# Sindika.AspNet.Connection - Architecture

## Overview

The Sindika.AspNet.Connection library follows a consistent, modular architecture designed for maintainability, testability, and ease of use. Each connection module follows the same structural pattern, making it easy to learn one module and apply that knowledge to others.

## Core Design Patterns

### 1. Options Pattern

All configuration is handled using ASP.NET Core's Options pattern, enabling:

- Strong typing for configuration
- Validation at startup
- Hot reload support
- Dependency injection integration

```csharp
services.Configure<RabbitmqSettings>(configuration.GetSection("RabbitmqSettings"));
```

### 2. Singleton Services

Connection managers and services are registered as singletons to:

- Maintain single connection pool
- Reduce resource overhead
- Ensure consistent state across requests

### 3. Extension Methods

Each module provides an extension method for clean service registration:

```csharp
public static class RabbitmqExtensions
{
    public static IServiceCollection AddRabbitMQ(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<RabbitmqSettings>(configuration.GetSection("RabbitmqSettings"));
        services.AddSingleton<RabbitmqConnectionManager>();
        services.AddSingleton<RabbitmqService>();
        services.AddSingleton<RabbitmqHealthChecker>();
        return services;
    }
}
```

## Component Structure

Each connection module contains the following components:

```
src/
└── [ServiceName]/
    ├── [ServiceName]Settings.cs           # Configuration model
    ├── [ServiceName]ConnectionManager.cs  # Connection lifecycle
    ├── [ServiceName]Extensions.cs         # DI registration
    ├── [ServiceName]HealthChecker.cs      # Health monitoring
    ├── [ServiceName]Secret.cs             # Secret model
    └── [ServiceName]Service.cs            # (optional) Operations
```

### Settings Class

Defines the configuration properties for connecting to the service:

```csharp
public class RabbitmqSettings
{
    public string HostName { get; set; } = string.Empty;
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string VirtualHost { get; set; } = "/";

    public string GetConnectionString()
    {
        // Build and return connection string
    }
}
```

**Key Features:**

- Default values for optional properties
- `GetConnectionString()` method for standardized connection strings
- `ToString()` override with password masking for safe logging

### ConnectionManager Class

Manages the connection lifecycle and validation:

```csharp
public class RabbitmqConnectionManager
{
    private readonly RabbitmqSettings _settings;
    private readonly SecretManager<RabbitmqSecret> _secretManager;
    private readonly ILogger<RabbitmqConnectionManager> _logger;

    // Constructor with dependency injection
    public RabbitmqConnectionManager(
        IOptions<RabbitmqSettings> settings,
        SecretManager<RabbitmqSecret> secretManager,
        ILogger<RabbitmqConnectionManager> logger)
    {
        _settings = settings.Value;
        _secretManager = secretManager;
        _logger = logger;
    }

    // Fetch credentials from secret provider
    public async Task FetchSecret() { ... }

    // Get connection string
    public string GetConnectionString() { ... }

    // Validate settings
    private void ValidateSettings() { ... }
}
```

**Key Features:**

- Secret manager integration for secure credential fetching
- Settings validation with detailed error messages
- Logging for diagnostics

### Extensions Class

Provides clean DI registration:

```csharp
public static class RabbitmqExtensions
{
    public static IServiceCollection AddRabbitMQ(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register settings
        services.Configure<RabbitmqSettings>(
            configuration.GetSection("RabbitmqSettings"));

        // Register secret manager settings
        services.Configure<SecretManagerSettings<RabbitmqSecret>>(
            configuration.GetSection("RabbitmqSettings:SecretManager"));

        // Register services
        services.AddSingleton<SecretManager<RabbitmqSecret>>();
        services.AddSingleton<RabbitmqConnectionManager>();
        services.AddSingleton<RabbitmqService>();
        services.AddSingleton<RabbitmqHealthChecker>();

        return services;
    }
}
```

### HealthChecker Class

Provides connection health verification:

```csharp
public class RabbitmqHealthChecker
{
    private readonly RabbitmqService _rabbitmqService;
    private readonly ILogger<RabbitmqHealthChecker> _logger;

    public async Task CheckRabbitmqHealthAsync()
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        // Perform health check operation
        // (e.g., publish/consume test message)

        stopwatch.Stop();
        _logger.LogInformation(
            "RabbitMQ ping successful: {TotalMilliseconds} ms",
            stopwatch.Elapsed.TotalMilliseconds);
    }
}
```

**Key Features:**

- Performance timing with Stopwatch
- Structured logging
- Exception handling with detailed error messages

### Secret Class

Defines the credential structure for secret management:

```csharp
// Most modules extend DatabaseSecret
public class RabbitmqSecret : DatabaseSecret { }

// Some modules have custom secret properties
public class KafkaSecret : ISecrets
{
    public string SslKeyPassword { get; set; } = string.Empty;

    public void Validate() { ... }
    public void FromDictionary(IDictionary<string, object> dictionary) { ... }
}
```

## Namespace Organization

```
Sindika.AspNet.Connection
├── Citus         # Distributed PostgreSQL
├── InfluxDb      # Time-series database
├── Kafka         # Message streaming
├── MongoDb       # NoSQL database
├── Mqtt          # IoT messaging
├── Postgresql    # Relational database
├── Rabbitmq      # Message broker
│   └── Models    # Exchange, Queue, QueueBind configs
└── Redis         # In-memory cache
```

## Dependency Injection Flow

```
┌─────────────────────────────────────────────────────────────┐
│                      Program.cs                              │
│  builder.Services.AddRabbitMQ(configuration);               │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                    Extensions Class                          │
│  - Configure<Settings>                                       │
│  - Configure<SecretManagerSettings>                          │
│  - AddSingleton<SecretManager>                               │
│  - AddSingleton<ConnectionManager>                           │
│  - AddSingleton<Service>                                     │
│  - AddSingleton<HealthChecker>                               │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                    Application Startup                       │
│  var manager = services.GetRequiredService<...Manager>();    │
│  await manager.FetchSecret();                                │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                    Service Usage                             │
│  public MyClass(ServiceType service) { ... }                 │
│  await service.DoOperationAsync();                           │
└─────────────────────────────────────────────────────────────┘
```

## Service Lifecycle

### Initialization Phase

1. **Configuration Binding**: Settings loaded from appsettings.json
2. **Service Registration**: Singleton services registered in DI container
3. **Secret Fetching**: `FetchSecret()` retrieves credentials from provider
4. **Validation**: Settings validated for required values
5. **Connection Setup**: Initial connection established (if applicable)

### Runtime Phase

1. **Service Injection**: Services injected into consuming classes
2. **Operation Execution**: Service methods called for operations
3. **Connection Management**: Automatic reconnection on failure
4. **Health Monitoring**: Health checks performed periodically

### Shutdown Phase

1. **Graceful Disconnect**: Connections properly closed
2. **Resource Cleanup**: IAsyncDisposable pattern for cleanup
3. **Logging**: Final status logged

## Error Handling Strategy

```csharp
public async Task FetchSecret()
{
    try
    {
        if (string.IsNullOrEmpty(_secretManager.Settings.Provider))
        {
            _logger.LogWarning("No secret provider configured, using appsettings value.");
        }
        else
        {
            _secretManager.Initialize();
            var secret = await _secretManager.GetSecretAsync();
            // Apply secret values
        }
        ValidateSettings();
    }
    catch (ArgumentException ex)
    {
        _logger.LogError(ex, "Settings validation failed: {Message}", ex.Message);
        throw;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to initialize connection: {Message}", ex.Message);
        throw;
    }
}
```

## Module Comparison

| Module     | Has Service Class         | Special Features                     |
| ---------- | ------------------------- | ------------------------------------ |
| RabbitMQ   | ✅ RabbitmqService        | Publish, Consume, Queue management   |
| PostgreSQL | ❌                        | Connection string only               |
| Redis      | ✅ RedisConnectionService | IConnectionMultiplexer provider      |
| MongoDB    | ❌                        | IMongoClient/IMongoDatabase provider |
| InfluxDB   | ✅ InfluxDbService        | Write and Query operations           |
| MQTT       | ❌                        | IMqttClient with Connect/Disconnect  |
| Kafka      | ❌                        | ProducerConfig provider              |
| Citus      | ❌                        | Connection string only               |

## Related Documentation

- [Secret Management](./11-secret-management.md) - Credential management details
- [Health Checks](./12-health-checks.md) - Health monitoring implementation
- [Best Practices](./13-best-practices.md) - Usage guidelines
