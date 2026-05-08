# Sindika.AspNet.Connection - Best Practices

## Overview

This document provides best practices and recommendations for using the Sindika.AspNet.Connection library effectively in production applications.

---

## Dependency Injection

### 1. Use Extension Methods

When available, use the provided extension methods for clean registration:

```csharp
// ✅ Good - Use extension methods
builder.Services.AddPostgresql(builder.Configuration);
builder.Services.AddRabbitMQ(builder.Configuration);
builder.Services.AddRedis(builder.Configuration);

// ❌ Avoid - Manual registration (unless no extension exists)
builder.Services.Configure<PostgresqlSettings>(...);
builder.Services.AddSingleton<PostgresqlConnectionManager>();
```

### 2. Register All Required Services at Startup

Don't lazy-load connection managers. Register everything upfront:

```csharp
var builder = WebApplication.CreateBuilder(args);

// Register all connection services together
builder.Services.AddPostgresql(builder.Configuration);
builder.Services.AddRabbitMQ(builder.Configuration);
builder.Services.AddRedis(builder.Configuration);
builder.Services.AddMQTT(builder.Configuration);

var app = builder.Build();
```

### 3. Initialize Connections Before App.Run()

```csharp
var app = builder.Build();

// ✅ Initialize all connections before running
var postgresManager = app.Services.GetRequiredService<PostgresqlConnectionManager>();
await postgresManager.FetchSecret();

var rabbitmqManager = app.Services.GetRequiredService<RabbitmqConnectionManager>();
await rabbitmqManager.FetchSecret();

app.Run();  // Start accepting requests only after connections are ready
```

---

## Configuration

### 1. Use Environment-Specific Settings

```json
// appsettings.Development.json
{
  "PostgresqlSettings": {
    "Host": "localhost",
    "Username": "dev_user",
    "Password": "dev_password"
  }
}

// appsettings.Production.json
{
  "PostgresqlSettings": {
    "Host": "prod-db.internal",
    "SecretManager": {
      "Provider": "vault",
      "SecretName": "postgres/prod"
    }
  }
}
```

### 2. Override with Environment Variables

```csharp
builder.Configuration.AddEnvironmentVariables();
```

```bash
# Override in deployment
POSTGRESQLSETTINGS__HOST=prod-replica.internal
REDISSETTINGS__PORT=6380
```

### 3. Validate Configuration Early

```csharp
try
{
    await connectionManager.FetchSecret();
}
catch (ArgumentException ex)
{
    logger.LogCritical(ex, "Configuration validation failed");
    Environment.Exit(1);  // Fail fast
}
```

---

## Error Handling

### 1. Fail Fast on Startup

Don't attempt to recover from configuration errors:

```csharp
// ✅ Good - Fail immediately on startup errors
try
{
    await postgresManager.FetchSecret();
    await postgresHealthChecker.CheckPostgresqlHealthAsync();
}
catch (Exception ex)
{
    logger.LogCritical(ex, "Cannot start application");
    throw;
}

// ❌ Avoid - Silently ignoring startup errors
try
{
    await postgresManager.FetchSecret();
}
catch { /* ignored */ }
```

### 2. Handle Runtime Errors Gracefully

```csharp
public async Task ProcessMessageAsync(string message)
{
    try
    {
        await _rabbitmqService.PublishMessageAsync(exchange, routingKey, message);
    }
    catch (AlreadyClosedException ex)
    {
        _logger.LogWarning(ex, "RabbitMQ connection closed, will retry");
        // Implement retry logic
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Failed to publish message");
        throw;
    }
}
```

### 3. Use Structured Logging

```csharp
// ✅ Good - Structured logging with context
_logger.LogError(ex,
    "Failed to connect to {Service} at {Host}:{Port}",
    "PostgreSQL", settings.Host, settings.Port);

// ❌ Avoid - String concatenation
_logger.LogError($"Failed to connect to PostgreSQL at {settings.Host}");
```

---

## Security

### 1. Never Commit Credentials

```gitignore
# .gitignore
appsettings.Development.json
appsettings.Local.json
secrets.json
*.pem
*.key
```

### 2. Use Secret Managers in Production

```json
{
  "PostgresqlSettings": {
    "Host": "db.example.com",
    "Username": "",
    "Password": "",
    "SecretManager": {
      "Provider": "vault",
      "SecretName": "postgres/production"
    }
  }
}
```

### 3. Use TLS/SSL When Available

```json
{
  "PostgresqlSettings": {
    "SSLMode": "Require"
  },
  "MongoDbSettings": {
    "UseTls": true
  },
  "MqttSettings": {
    "UseTls": true
  }
}
```

### 4. Mask Passwords in Logs

The library masks passwords in `ToString()` methods. Use them for logging:

```csharp
_logger.LogInformation("Connecting with settings: {Settings}",
    settings.ToString());  // Password will be masked as ****
```

---

## Connection Resilience

### 1. Initialize Connections Before Use

```csharp
// ✅ Good - Initialize at startup
var app = builder.Build();
var mqttManager = app.Services.GetRequiredService<MqttConnectionManager>();
await mqttManager.FetchSecret();
await mqttManager.ConnectAsync();
app.Run();
```

### 2. Handle Reconnection

```csharp
public class ResilientMessageService
{
    private readonly MqttConnectionManager _mqttManager;

    public async Task PublishAsync(string topic, string message)
    {
        var client = _mqttManager.GetMqttClient();

        // Check connection and reconnect if needed
        if (client == null || !client.IsConnected)
        {
            await _mqttManager.ConnectAsync();
            client = _mqttManager.GetMqttClient();
        }

        await client!.PublishAsync(...);
    }
}
```

### 3. Use Cancellation Tokens

```csharp
public class MessageConsumer : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _rabbitmqService.ConsumeMessageAsync(
            exchangeConfig,
            queueConfig,
            queueBindConfig,
            async (msg) => await ProcessAsync(msg),
            stoppingToken  // Pass cancellation token
        );
    }
}
```

---

## Health Checks

### 1. Run at Startup and Periodically

```csharp
// Startup
await healthChecker.CheckPostgresqlHealthAsync();

// Periodic (via background service or health endpoint)
app.MapHealthChecks("/health");
```

### 2. Use Dedicated Resources for Health Checks

```csharp
// RabbitMQ - Use auto-delete exchange/queue
var exchangeConfig = new RabbitmqExchangeConfig
{
    Name = "health-check",
    AutoDelete = true  // Clean up automatically
};
```

### 3. Set Reasonable Timeouts

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
try
{
    await healthChecker.CheckHealthAsync();
}
catch (OperationCanceledException)
{
    _logger.LogWarning("Health check timed out");
}
```

---

## Message Queue Patterns

### 1. Use Durable Queues in Production

```csharp
// ✅ Production configuration
var queueConfig = new RabbitmqQueueConfig
{
    Name = "order-events",
    Durable = true,      // Survive broker restart
    Exclusive = false,   // Allow multiple consumers
    AutoDelete = false   // Don't delete on disconnect
};

// ❌ Development only
var queueConfig = new RabbitmqQueueConfig
{
    Name = "temp-queue",
    Durable = false,
    AutoDelete = true
};
```

### 2. Handle Message Processing Errors

```csharp
await _rabbitmqService.ConsumeMessageAsync(
    exchangeConfig,
    queueConfig,
    queueBindConfig,
    async (message) =>
    {
        try
        {
            await ProcessMessageAsync(message);
            // Auto-acknowledged on success
        }
        catch (InvalidDataException)
        {
            // Log and discard invalid messages
            _logger.LogWarning("Invalid message discarded");
            // Don't rethrow - message acknowledged
        }
        // Other exceptions cause Nack + requeue
    },
    stoppingToken
);
```

### 3. Use BackgroundService for Consumers

```csharp
// ✅ Good - Proper lifecycle management
public class OrderConsumer : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _rabbitmqService.ConsumeMessageAsync(..., stoppingToken);
    }
}

// ❌ Avoid - Fire and forget
Task.Run(() => _rabbitmqService.ConsumeMessageAsync(...));
```

---

## Performance

### 1. Reuse Connections

All connection managers are registered as singletons. Don't create new instances:

```csharp
// ✅ Good - Inject and reuse
public class MyService
{
    private readonly RedisConnectionManager _redisManager;

    public MyService(RedisConnectionManager redisManager)
    {
        _redisManager = redisManager;  // Reused singleton
    }
}

// ❌ Avoid - Creating new instances
var manager = new RedisConnectionManager(...);
```

### 2. Use Connection Pooling

PostgreSQL and Citus support connection pooling:

```json
{
  "PostgresqlSettings": {
    "MaxPoolSize": "20"
  }
}
```

### 3. Batch Operations When Possible

```csharp
// Kafka - Use batch producing
public async Task ProduceBatchAsync(IEnumerable<string> messages)
{
    using var producer = new ProducerBuilder<Null, string>(config).Build();

    foreach (var message in messages)
    {
        producer.Produce(topic, new Message<Null, string> { Value = message });
    }

    producer.Flush(TimeSpan.FromSeconds(10));  // Wait for all
}
```

---

## Graceful Shutdown

### 1. Clean Up Connections

```csharp
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();

lifetime.ApplicationStopping.Register(async () =>
{
    _logger.LogInformation("Shutting down connections...");

    // Stop message consumers first
    if (!string.IsNullOrEmpty(_consumerTag))
    {
        await _rabbitmqService.StopConsumingAsync(_consumerTag);
    }

    // Disconnect MQTT
    await _mqttManager.DisconnectAsync();

    // RabbitMQ service implements IAsyncDisposable
    await _rabbitmqService.DisposeAsync();
});
```

### 2. Handle Cancellation in Background Services

```csharp
protected override async Task ExecuteAsync(CancellationToken stoppingToken)
{
    try
    {
        await ConsumeMessagesAsync(stoppingToken);
    }
    catch (OperationCanceledException)
    {
        _logger.LogInformation("Consumer shutting down gracefully");
    }
}
```

---

## Testing

### 1. Mock Connection Managers

```csharp
[Fact]
public async Task ProcessOrder_PublishesMessage()
{
    var mockRabbitmq = new Mock<RabbitmqService>();
    var service = new OrderService(mockRabbitmq.Object);

    await service.ProcessOrderAsync(order);

    mockRabbitmq.Verify(
        x => x.PublishMessageAsync(
            It.IsAny<RabbitmqExchangeConfig>(),
            "order.created",
            It.IsAny<string>()),
        Times.Once);
}
```

### 2. Use TestContainers for Integration Tests

```csharp
public class IntegrationTests : IAsyncLifetime
{
    private readonly RabbitMqContainer _rabbitMq;

    public IntegrationTests()
    {
        _rabbitMq = new RabbitMqBuilder()
            .WithImage("rabbitmq:3-management")
            .Build();
    }

    public async Task InitializeAsync()
    {
        await _rabbitMq.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _rabbitMq.DisposeAsync();
    }
}
```

---

## Summary Checklist

| Category        | Practice                                   |
| --------------- | ------------------------------------------ |
| **Startup**     | Use extension methods for registration     |
| **Startup**     | Call FetchSecret() before App.Run()        |
| **Startup**     | Run health checks before accepting traffic |
| **Config**      | Use environment-specific settings files    |
| **Config**      | Use secret managers in production          |
| **Security**    | Enable TLS/SSL for all connections         |
| **Security**    | Never commit credentials to source control |
| **Errors**      | Fail fast on startup configuration errors  |
| **Errors**      | Use structured logging                     |
| **Resilience**  | Handle reconnection scenarios              |
| **Resilience**  | Use cancellation tokens                    |
| **Queues**      | Use durable queues in production           |
| **Queues**      | Implement consumers as BackgroundServices  |
| **Performance** | Reuse connection singletons                |
| **Shutdown**    | Implement graceful shutdown                |

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Health monitoring
