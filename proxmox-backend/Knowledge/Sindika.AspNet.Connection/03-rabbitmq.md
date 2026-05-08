# Sindika.AspNet.Connection - RabbitMQ

## Overview

The RabbitMQ module provides comprehensive message broker integration for ASP.NET Core applications. It supports publishing messages, consuming messages (both push and pull patterns), queue management, and health checking.

## Namespace

```csharp
using Sindika.AspNet.Connection.Rabbitmq;
using Sindika.AspNet.Connection.Rabbitmq.Models;
```

## Components

| Class                       | Description                                               |
| --------------------------- | --------------------------------------------------------- |
| `RabbitmqSettings`          | Configuration model for RabbitMQ connection               |
| `RabbitmqConnectionManager` | Connection lifecycle management                           |
| `RabbitmqService`           | Messaging operations (publish, consume, queue management) |
| `RabbitmqHealthChecker`     | Connection health monitoring                              |
| `RabbitmqSecret`            | Secret model for credentials                              |
| `RabbitmqExchangeConfig`    | Exchange configuration model                              |
| `RabbitmqQueueConfig`       | Queue configuration model                                 |
| `RabbitmqQueueBindConfig`   | Queue binding configuration model                         |

---

## Configuration

### appsettings.json

```json
{
  "RabbitmqSettings": {
    "HostName": "rabbitmq-host",
    "Port": 5672,
    "UserName": "rabbitmq-username",
    "Password": "rabbitmq-password",
    "VirtualHost": "/",
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  }
}
```

### RabbitmqSettings Properties

| Property      | Type   | Default | Description              |
| ------------- | ------ | ------- | ------------------------ |
| `HostName`    | string | `""`    | RabbitMQ server hostname |
| `Port`        | int    | `5672`  | RabbitMQ server port     |
| `UserName`    | string | `""`    | Connection username      |
| `Password`    | string | `""`    | Connection password      |
| `VirtualHost` | string | `"/"`   | Virtual host name        |

### Connection String Format

The `GetConnectionString()` method generates an AMQP URI:

```
amqp://username:password@hostname:port/virtualhost
```

---

## Service Registration

Register RabbitMQ services in `Program.cs`:

```csharp
using Sindika.AspNet.Connection.Rabbitmq;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// Add environment variables
configuration.AddEnvironmentVariables();

// Register RabbitMQ services
builder.Services.AddRabbitMQ(configuration);

var app = builder.Build();
```

### Registered Services

The `AddRabbitMQ` extension method registers:

| Service                         | Lifetime  | Description           |
| ------------------------------- | --------- | --------------------- |
| `RabbitmqSettings`              | Options   | Configuration binding |
| `SecretManager<RabbitmqSecret>` | Singleton | Secret management     |
| `RabbitmqConnectionManager`     | Singleton | Connection management |
| `RabbitmqService`               | Singleton | Messaging operations  |
| `RabbitmqHealthChecker`         | Singleton | Health checking       |

---

## Initialization

Fetch secrets and validate connection at application startup:

```csharp
var app = builder.Build();

// Fetch secrets and validate settings
var rabbitmqManager = app.Services.GetRequiredService<RabbitmqConnectionManager>();
await rabbitmqManager.FetchSecret();

// Optional: Run health check
var healthChecker = app.Services.GetRequiredService<RabbitmqHealthChecker>();
await healthChecker.CheckRabbitmqHealthAsync();

app.Run();
```

---

## Configuration Models

### RabbitmqExchangeConfig

Configuration for declaring an exchange:

```csharp
public class RabbitmqExchangeConfig
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = ExchangeType.Direct;  // "direct", "fanout", "topic", "headers"
    public bool Durable { get; set; } = false;               // Survive broker restart
    public bool AutoDelete { get; set; } = false;            // Delete when no longer in use
    public IDictionary<string, object?>? Arguments { get; set; } = null;
    public bool NoWait { get; set; } = false;
    public CancellationToken CancellationToken { get; set; } = default;
}
```

**Exchange Types:**

- `ExchangeType.Direct` - Route by exact routing key match
- `ExchangeType.Fanout` - Broadcast to all bound queues
- `ExchangeType.Topic` - Route by pattern matching on routing key
- `ExchangeType.Headers` - Route by message headers

### RabbitmqQueueConfig

Configuration for declaring a queue:

```csharp
public class RabbitmqQueueConfig
{
    public string Name { get; set; } = string.Empty;
    public bool Durable { get; set; } = false;      // Survive broker restart
    public bool Exclusive { get; set; } = false;    // Used by only one connection
    public bool AutoDelete { get; set; } = false;   // Delete when consumer cancels
    public IDictionary<string, object?>? Arguments { get; set; } = null;
    public bool Passive { get; set; } = false;
    public bool NoWait { get; set; } = false;
    public CancellationToken CancellationToken { get; set; } = default;
}
```

### RabbitmqQueueBindConfig

Configuration for binding a queue to an exchange:

```csharp
public class RabbitmqQueueBindConfig
{
    public string Queue { get; set; } = string.Empty;      // Queue name to bind
    public string Exchange { get; set; } = string.Empty;   // Exchange name to bind to
    public string RoutingKey { get; set; } = string.Empty; // Routing key for binding
    public IDictionary<string, object?>? Arguments { get; set; } = null;
    public bool NoWait { get; set; } = false;
    public CancellationToken CancellationToken { get; set; } = default;
}
```

---

## RabbitmqService API

### Constructor

```csharp
public RabbitmqService(
    RabbitmqConnectionManager rabbitmqConnectionManager,
    ILogger<RabbitmqService> logger)
```

The service implements `IAsyncDisposable` for proper resource cleanup.

### Connection Features

- **Automatic Connection Management**: Connections are created on-demand
- **Retry Logic**: 3 retry attempts with exponential backoff
- **Auto Recovery**: `AutomaticRecoveryEnabled = true` with 10-second recovery interval
- **Topology Recovery**: `TopologyRecoveryEnabled = true`
- **Heartbeat**: 60-second heartbeat interval
- **Connection Timeout**: 30-second timeout

---

### Publishing Messages

Send a message to an exchange:

```csharp
public async Task PublishMessageAsync(
    RabbitmqExchangeConfig exchangeConfig,
    string routingKey,
    string message)
```

**Example:**

```csharp
public class OrderService
{
    private readonly RabbitmqService _rabbitmqService;

    public OrderService(RabbitmqService rabbitmqService)
    {
        _rabbitmqService = rabbitmqService;
    }

    public async Task SendOrderCreatedAsync(string orderId)
    {
        var exchangeConfig = new RabbitmqExchangeConfig
        {
            Name = "order-exchange",
            Type = ExchangeType.Direct,
            Durable = true,
            AutoDelete = false
        };

        var routingKey = "order.created";
        var message = JsonSerializer.Serialize(new { OrderId = orderId });

        await _rabbitmqService.PublishMessageAsync(exchangeConfig, routingKey, message);
    }
}
```

**Message Properties:**

- Messages are published with `Persistent = true` for durability

---

### Consuming Messages (Push-Based)

Start a consumer that receives messages as they arrive:

```csharp
public async Task<string> ConsumeMessageAsync(
    RabbitmqExchangeConfig exchangeConfig,
    RabbitmqQueueConfig queueConfig,
    RabbitmqQueueBindConfig queueBindConfig,
    Func<string, Task> onMessageReceived,
    CancellationToken cancellationToken = default)
```

**Returns:** Consumer tag (string) for stopping the consumer later.

**Example with BackgroundService:**

```csharp
public class OrderConsumerService : BackgroundService
{
    private readonly RabbitmqService _rabbitmqService;
    private readonly ILogger<OrderConsumerService> _logger;
    private string? _consumerTag;

    public OrderConsumerService(
        RabbitmqService rabbitmqService,
        ILogger<OrderConsumerService> logger)
    {
        _rabbitmqService = rabbitmqService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var exchangeConfig = new RabbitmqExchangeConfig
            {
                Name = "order-exchange",
                Type = ExchangeType.Direct,
                Durable = true,
                AutoDelete = false
            };

            var queueConfig = new RabbitmqQueueConfig
            {
                Name = "order-queue",
                Durable = true,
                Exclusive = false,
                AutoDelete = false
            };

            var queueBindConfig = new RabbitmqQueueBindConfig
            {
                Queue = "order-queue",
                Exchange = "order-exchange",
                RoutingKey = "order.created"
            };

            // Start consuming messages
            _consumerTag = await _rabbitmqService.ConsumeMessageAsync(
                exchangeConfig,
                queueConfig,
                queueBindConfig,
                async (message) =>
                {
                    _logger.LogInformation("Received message: {Message}", message);
                    await ProcessOrderAsync(message);
                },
                stoppingToken
            );

            _logger.LogInformation("Consumer started with tag: {ConsumerTag}", _consumerTag);

            // Keep the service running
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Consumer service is stopping...");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in consumer service");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(_consumerTag))
        {
            await _rabbitmqService.StopConsumingAsync(_consumerTag, cancellationToken);
            _logger.LogInformation("Consumer stopped");
        }

        await base.StopAsync(cancellationToken);
    }

    private async Task ProcessOrderAsync(string message)
    {
        // Business logic here
        _logger.LogInformation("Processing order: {Message}", message);
        await Task.CompletedTask;
    }
}
```

**Register the BackgroundService:**

```csharp
builder.Services.AddHostedService<OrderConsumerService>();
```

**Message Handling:**

- Messages are automatically acknowledged after successful processing
- On exception, messages are Nack'd and requeued for retry

---

### Getting Single Message (Pull-Based)

Fetch a single message from a queue on-demand:

```csharp
public async Task<string> GetMessageAsync(
    RabbitmqExchangeConfig exchangeConfig,
    RabbitmqQueueConfig queueConfig,
    RabbitmqQueueBindConfig queueBindConfig,
    bool autoAck = false)
```

**Returns:** The message content, or empty string if no message is available.

**Example:**

```csharp
public class OrderProcessingService
{
    private readonly RabbitmqService _rabbitmqService;

    public OrderProcessingService(RabbitmqService rabbitmqService)
    {
        _rabbitmqService = rabbitmqService;
    }

    public async Task<string> GetNextOrderAsync()
    {
        var exchangeConfig = new RabbitmqExchangeConfig
        {
            Name = "order-exchange",
            Type = ExchangeType.Direct,
            Durable = true
        };

        var queueConfig = new RabbitmqQueueConfig
        {
            Name = "order-queue",
            Durable = true,
            Exclusive = false,
            AutoDelete = false
        };

        var queueBindConfig = new RabbitmqQueueBindConfig
        {
            Queue = "order-queue",
            Exchange = "order-exchange",
            RoutingKey = "order.created"
        };

        // Get single message (returns empty string if no message available)
        var message = await _rabbitmqService.GetMessageAsync(
            exchangeConfig,
            queueConfig,
            queueBindConfig,
            autoAck: false  // Set to true for auto-acknowledge
        );

        return message;
    }
}
```

---

### Message Acknowledgment

Manually acknowledge a message:

```csharp
public async Task AcknowledgeMessageAsync(ulong deliveryTag)
```

> **Note:** When using `ConsumeMessageAsync`, messages are automatically acknowledged after the callback completes successfully.

---

### Stopping a Consumer

Stop a running consumer by its tag:

```csharp
public async Task StopConsumingAsync(
    string consumerTag,
    CancellationToken cancellationToken = default)
```

---

### Queue Management

Delete a queue:

```csharp
public async Task DeleteQueueAsync(string queueName)
```

**Example:**

```csharp
public async Task CleanupAsync()
{
    await _rabbitmqService.DeleteQueueAsync("order-queue");
}
```

---

## Health Checking

The `RabbitmqHealthChecker` verifies connectivity by publishing and retrieving a test message:

```csharp
public class RabbitmqHealthChecker
{
    public async Task CheckRabbitmqHealthAsync()
    {
        // Creates "health-check" exchange and "health-check.queue" queue
        // Publishes and retrieves a test message
        // Logs timing information
    }
}
```

**Usage:**

```csharp
var healthChecker = app.Services.GetRequiredService<RabbitmqHealthChecker>();
await healthChecker.CheckRabbitmqHealthAsync();
```

---

## Connection Events

The service handles the following connection events:

- `ConnectionShutdownAsync` - Logs when connection shuts down
- `ConnectionBlockedAsync` - Logs when connection is blocked
- `ConnectionUnblockedAsync` - Logs when connection is unblocked

---

## Best Practices

### 1. Use BackgroundService for Consumers

Always implement consumers as `BackgroundService` or `IHostedService` for proper lifecycle management.

### 2. Handle Cancellation Tokens

Pass `CancellationToken` to enable graceful shutdown:

```csharp
_consumerTag = await _rabbitmqService.ConsumeMessageAsync(
    ...,
    stoppingToken  // Pass the cancellation token
);
```

### 3. Use Durable Queues and Exchanges

For production, always use durable configurations:

```csharp
var queueConfig = new RabbitmqQueueConfig
{
    Name = "my-queue",
    Durable = true,      // Survive broker restart
    Exclusive = false,   // Allow multiple connections
    AutoDelete = false   // Don't delete on consumer cancel
};
```

### 4. Handle Errors in Message Processing

The consumer automatically Nacks and requeues messages on exception, but you should handle expected errors:

```csharp
async (message) =>
{
    try
    {
        await ProcessMessageAsync(message);
    }
    catch (InvalidDataException)
    {
        _logger.LogWarning("Invalid message format, discarding");
        // Don't rethrow - message will be acknowledged
    }
    // Other exceptions will cause Nack and requeue
}
```

### 5. Dispose Service Properly

The `RabbitmqService` implements `IAsyncDisposable`. In most cases, the DI container handles disposal automatically.

---

## Complete Example

```csharp
// Program.cs
using Sindika.AspNet.Connection.Rabbitmq;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRabbitMQ(builder.Configuration);
builder.Services.AddHostedService<OrderConsumerService>();
builder.Services.AddScoped<OrderService>();

var app = builder.Build();

// Initialize RabbitMQ
var rabbitmqManager = app.Services.GetRequiredService<RabbitmqConnectionManager>();
await rabbitmqManager.FetchSecret();

var healthChecker = app.Services.GetRequiredService<RabbitmqHealthChecker>();
await healthChecker.CheckRabbitmqHealthAsync();

app.MapPost("/orders", async (OrderService orderService, OrderRequest request) =>
{
    await orderService.CreateOrderAsync(request);
    return Results.Ok();
});

app.Run();
```

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Health monitoring
- [Best Practices](./13-best-practices.md) - Usage guidelines
