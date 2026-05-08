# Sindika.AspNet.Connection - Kafka

## Overview

The Kafka module provides connection management for Apache Kafka message streaming in ASP.NET Core applications. It supports SSL/TLS connections, producer configuration, and health checking.

## Namespace

```csharp
using Sindika.AspNet.Connection.Kafka;
```

## Components

| Class                    | Description                                       |
| ------------------------ | ------------------------------------------------- |
| `KafkaSettings`          | Configuration model for Kafka connection          |
| `KafkaConnectionManager` | Connection lifecycle and producer config provider |
| `KafkaHealthChecker`     | Cluster health monitoring                         |
| `KafkaSecret`            | Secret model with SSL key password                |

---

## Configuration

### appsettings.json

```json
{
  "KafkaSettings": {
    "BootstrapServers": "localhost:9092",
    "ZookeeperConnect": "localhost:2181",
    "GroupId": "my-consumer-group",
    "Topic": "my-topic",
    "EnableAutoCommit": true,
    "AutoOffsetReset": "earliest",
    "SecurityProtocol": "PLAINTEXT",
    "SslCaLocation": "",
    "SslCertificateLocation": "",
    "SslKeyLocation": "",
    "SslKeyPassword": "",
    "Retries": "3",
    "RequestTimeoutMs": "30000",
    "RetryBackoffMs": "100",
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  }
}
```

### KafkaSettings Properties

| Property                 | Type   | Default | Description                       |
| ------------------------ | ------ | ------- | --------------------------------- |
| `BootstrapServers`       | string | `""`    | Kafka broker addresses            |
| `ZookeeperConnect`       | string | `""`    | Zookeeper connection string       |
| `GroupId`                | string | `""`    | Consumer group ID                 |
| `Topic`                  | string | `""`    | Default topic                     |
| `EnableAutoCommit`       | bool   | -       | Enable auto-commit offsets        |
| `AutoOffsetReset`        | string | `""`    | Offset reset behavior             |
| `SecurityProtocol`       | string | `""`    | Security protocol (PLAINTEXT/SSL) |
| `SslCaLocation`          | string | `""`    | CA certificate path               |
| `SslCertificateLocation` | string | `""`    | Client certificate path           |
| `SslKeyLocation`         | string | `""`    | Client key path                   |
| `SslKeyPassword`         | string | `""`    | Client key password               |
| `Retries`                | string | `""`    | Number of retries                 |
| `RequestTimeoutMs`       | string | `""`    | Request timeout (ms)              |
| `RetryBackoffMs`         | string | `""`    | Retry backoff (ms)                |

### Security Protocols

| Protocol         | Description                        |
| ---------------- | ---------------------------------- |
| `PLAINTEXT`      | No encryption or authentication    |
| `SSL`            | SSL/TLS encryption                 |
| `SASL_PLAINTEXT` | SASL authentication, no encryption |
| `SASL_SSL`       | SASL authentication with SSL/TLS   |

### Auto Offset Reset Options

| Option     | Description                           |
| ---------- | ------------------------------------- |
| `earliest` | Start from earliest available message |
| `latest`   | Start from latest message             |
| `none`     | Throw error if no offset found        |

---

## Service Registration

> **Note:** The Kafka module does not include a built-in extension method. Register services manually:

```csharp
using Sindika.AspNet.Connection.Kafka;
using Sindika.AspNet.SecretManager.Manager;

var builder = WebApplication.CreateBuilder(args);

// Register Kafka services manually
builder.Services.Configure<KafkaSettings>(
    builder.Configuration.GetSection("KafkaSettings"));
builder.Services.Configure<SecretManagerSettings<KafkaSecret>>(
    builder.Configuration.GetSection("KafkaSettings:SecretManager"));
builder.Services.AddSingleton<SecretManager<KafkaSecret>>();
builder.Services.AddSingleton<KafkaConnectionManager>();
builder.Services.AddSingleton<KafkaHealthChecker>();

var app = builder.Build();
```

---

## Initialization

Fetch secrets and validate connection at startup:

```csharp
var app = builder.Build();

// Fetch secrets and validate settings
var kafkaManager = app.Services.GetRequiredService<KafkaConnectionManager>();
await kafkaManager.FetchSecret();

// Optional: Run health check
var healthChecker = app.Services.GetRequiredService<KafkaHealthChecker>();
await healthChecker.CheckKafkaHealthAsync();

app.Run();
```

---

## KafkaConnectionManager API

### Constructor

```csharp
public KafkaConnectionManager(
    IOptions<KafkaSettings> kafkaSettings,
    SecretManager<KafkaSecret> secretManager,
    ILogger<KafkaConnectionManager> logger)
```

### FetchSecret

Fetch SSL key password and validate settings:

```csharp
public async Task FetchSecret()
```

### GetConnectionString

Get the connection string representation:

```csharp
public string GetConnectionString()
```

### GetProducerConfig

Get the configured Kafka producer configuration:

```csharp
public ProducerConfig GetProducerConfig()
```

**Returns:** `ProducerConfig` with:

- `BootstrapServers`
- `SecurityProtocol` (Plaintext or SSL)
- SSL certificate locations
- SSL key password
- Message timeout
- Retry configuration

---

## ProducerConfig Details

```csharp
public ProducerConfig GetProducerConfig()
{
    return new ProducerConfig
    {
        BootstrapServers = _kafkaSettings.BootstrapServers,
        SecurityProtocol = _kafkaSettings.SecurityProtocol == "PLAINTEXT"
            ? SecurityProtocol.Plaintext
            : SecurityProtocol.Ssl,
        SslCaLocation = _kafkaSettings.SslCaLocation,
        SslCertificateLocation = _kafkaSettings.SslCertificateLocation,
        SslKeyLocation = _kafkaSettings.SslKeyLocation,
        SslKeyPassword = _kafkaSettings.SslKeyPassword,
        MessageTimeoutMs = int.Parse(_kafkaSettings.RequestTimeoutMs),
        MessageSendMaxRetries = int.Parse(_kafkaSettings.Retries),
        RetryBackoffMs = int.Parse(_kafkaSettings.RetryBackoffMs)
    };
}
```

---

## Settings Validation

| Setting            | Validation                           |
| ------------------ | ------------------------------------ |
| `BootstrapServers` | Required, cannot be empty            |
| `GroupId`          | Required, cannot be empty            |
| `Topic`            | Required, cannot be empty            |
| `SslKeyPassword`   | If provided, must be >= 8 characters |

---

## Health Checking

### KafkaHealthChecker

Verifies Kafka connectivity by producing a test message:

```csharp
public async Task CheckKafkaHealthAsync()
{
    using var producer = new ProducerBuilder<Null, string>(
        _kafkaConnectionManager.GetProducerConfig()).Build();

    var message = new Message<Null, string> { Value = "Health check message" };
    var result = await producer.ProduceAsync("kafka-health-check", message);

    _logger.LogInformation("Kafka ping successful: {TotalMilliseconds} ms",
        stopwatch.Elapsed.TotalMilliseconds);
}
```

---

## KafkaSecret

The secret class includes SSL key password:

```csharp
public class KafkaSecret : ISecrets
{
    public string SslKeyPassword { get; set; } = string.Empty;

    public void Validate()
    {
        if (string.IsNullOrEmpty(SslKeyPassword))
            throw new ArgumentException("SslKeyPassword cannot be empty");
    }

    public void FromDictionary(IDictionary<string, object> dictionary)
    {
        if (dictionary.TryGetValue(nameof(SslKeyPassword), out var value))
        {
            SslKeyPassword = Convert.ToString(value) ?? string.Empty;
        }
    }
}
```

---

## Usage Examples

### Simple Producer

```csharp
public class KafkaProducerService
{
    private readonly KafkaConnectionManager _kafkaManager;
    private readonly ILogger<KafkaProducerService> _logger;

    public KafkaProducerService(
        KafkaConnectionManager kafkaManager,
        ILogger<KafkaProducerService> logger)
    {
        _kafkaManager = kafkaManager;
        _logger = logger;
    }

    public async Task ProduceAsync(string topic, string message)
    {
        using var producer = new ProducerBuilder<Null, string>(
            _kafkaManager.GetProducerConfig()).Build();

        var deliveryResult = await producer.ProduceAsync(
            topic,
            new Message<Null, string> { Value = message });

        _logger.LogInformation(
            "Delivered to {TopicPartitionOffset}",
            deliveryResult.TopicPartitionOffset);
    }
}
```

### Producer with Key

```csharp
public class OrderEventProducer
{
    private readonly KafkaConnectionManager _kafkaManager;
    private readonly ILogger<OrderEventProducer> _logger;

    public OrderEventProducer(
        KafkaConnectionManager kafkaManager,
        ILogger<OrderEventProducer> logger)
    {
        _kafkaManager = kafkaManager;
        _logger = logger;
    }

    public async Task PublishOrderEventAsync(string orderId, OrderEvent orderEvent)
    {
        var config = _kafkaManager.GetProducerConfig();

        using var producer = new ProducerBuilder<string, string>(config)
            .SetValueSerializer(Serializers.Utf8)
            .Build();

        var message = new Message<string, string>
        {
            Key = orderId,  // Ensures same order goes to same partition
            Value = JsonSerializer.Serialize(orderEvent)
        };

        var result = await producer.ProduceAsync("order-events", message);

        _logger.LogInformation(
            "Order event published: {OrderId} to partition {Partition}",
            orderId,
            result.Partition);
    }
}
```

### Consumer Service

```csharp
public class KafkaConsumerService : BackgroundService
{
    private readonly KafkaConnectionManager _kafkaManager;
    private readonly ILogger<KafkaConsumerService> _logger;

    public KafkaConsumerService(
        KafkaConnectionManager kafkaManager,
        ILogger<KafkaConsumerService> logger)
    {
        _kafkaManager = kafkaManager;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _kafkaManager.GetConnectionString()
                .Split(';')
                .FirstOrDefault(s => s.StartsWith("BootstrapServers="))
                ?.Split('=')[1] ?? "",
            GroupId = "my-consumer-group",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true
        };

        using var consumer = new ConsumerBuilder<Ignore, string>(config).Build();

        consumer.Subscribe("my-topic");

        _logger.LogInformation("Consumer started");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var result = consumer.Consume(stoppingToken);

                _logger.LogInformation(
                    "Received: {Value} from partition {Partition}",
                    result.Message.Value,
                    result.Partition);

                await ProcessMessageAsync(result.Message.Value);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Consumer stopping...");
        }
        finally
        {
            consumer.Close();
        }
    }

    private async Task ProcessMessageAsync(string message)
    {
        // Process the message
        await Task.CompletedTask;
    }
}
```

### Batch Producer

```csharp
public class BatchProducerService
{
    private readonly KafkaConnectionManager _kafkaManager;
    private readonly ILogger<BatchProducerService> _logger;

    public BatchProducerService(
        KafkaConnectionManager kafkaManager,
        ILogger<BatchProducerService> logger)
    {
        _kafkaManager = kafkaManager;
        _logger = logger;
    }

    public async Task ProduceBatchAsync(string topic, IEnumerable<string> messages)
    {
        using var producer = new ProducerBuilder<Null, string>(
            _kafkaManager.GetProducerConfig()).Build();

        foreach (var message in messages)
        {
            producer.Produce(topic, new Message<Null, string> { Value = message },
                deliveryReport =>
                {
                    if (deliveryReport.Error.Code != ErrorCode.NoError)
                    {
                        _logger.LogError(
                            "Delivery failed: {Error}",
                            deliveryReport.Error.Reason);
                    }
                });
        }

        // Wait for all messages to be delivered
        producer.Flush(TimeSpan.FromSeconds(10));

        _logger.LogInformation("Batch delivery completed");
    }
}
```

---

## SSL Configuration Example

```json
{
  "KafkaSettings": {
    "BootstrapServers": "kafka.example.com:9093",
    "GroupId": "my-consumer-group",
    "Topic": "my-topic",
    "SecurityProtocol": "SSL",
    "SslCaLocation": "/path/to/ca-cert.pem",
    "SslCertificateLocation": "/path/to/client-cert.pem",
    "SslKeyLocation": "/path/to/client-key.pem",
    "SslKeyPassword": "key-password"
  }
}
```

---

## Complete Example

```csharp
// Program.cs
using Sindika.AspNet.Connection.Kafka;
using Sindika.AspNet.SecretManager.Manager;

var builder = WebApplication.CreateBuilder(args);

// Register Kafka services
builder.Services.Configure<KafkaSettings>(
    builder.Configuration.GetSection("KafkaSettings"));
builder.Services.AddSingleton<SecretManager<KafkaSecret>>();
builder.Services.AddSingleton<KafkaConnectionManager>();
builder.Services.AddSingleton<KafkaHealthChecker>();
builder.Services.AddScoped<KafkaProducerService>();
builder.Services.AddHostedService<KafkaConsumerService>();

var app = builder.Build();

// Initialize Kafka
var kafkaManager = app.Services.GetRequiredService<KafkaConnectionManager>();
await kafkaManager.FetchSecret();

// Verify connection
var healthChecker = app.Services.GetRequiredService<KafkaHealthChecker>();
await healthChecker.CheckKafkaHealthAsync();

app.MapPost("/messages", async (string topic, string message, KafkaProducerService producer) =>
{
    await producer.ProduceAsync(topic, message);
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
