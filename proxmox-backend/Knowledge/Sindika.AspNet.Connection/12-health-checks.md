# Sindika.AspNet.Connection - Health Checks

## Overview

Each connection module in the Sindika.AspNet.Connection library includes a health checker class that verifies connectivity to the external service. Health checks are essential for monitoring application health and can be integrated with ASP.NET Core health check endpoints.

## Health Checker Pattern

All health checkers follow a consistent pattern:

```csharp
public class [Service]HealthChecker
{
    private readonly [Service]ConnectionManager _connectionManager;
    private readonly ILogger<[Service]HealthChecker> _logger;

    public [Service]HealthChecker(
        [Service]ConnectionManager connectionManager,
        ILogger<[Service]HealthChecker> logger)
    {
        _connectionManager = connectionManager;
        _logger = logger;
    }

    public async Task Check[Service]HealthAsync()
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        try
        {
            // Perform health check operation

            stopwatch.Stop();
            _logger.LogInformation(
                "[Service] ping successful: {TotalMilliseconds} ms",
                stopwatch.Elapsed.TotalMilliseconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Service] health check failed");
            throw;
        }
    }
}
```

---

## Health Check Methods by Module

| Module     | Health Check Method            | Check Mechanism     |
| ---------- | ------------------------------ | ------------------- |
| PostgreSQL | `CheckPostgresqlHealthAsync()` | `SELECT 1` query    |
| Citus      | `CheckCitusHealthAsync()`      | `SELECT 1` query    |
| Redis      | `CheckRedisHealthAsync()`      | `PingAsync()`       |
| MongoDB    | `CheckMongoDbHealthAsync()`    | `ping` command      |
| InfluxDB   | `CheckInfluxDbHealthAsync()`   | `PingAsync()`       |
| RabbitMQ   | `CheckRabbitmqHealthAsync()`   | Publish/Get message |
| MQTT       | `CheckMqttHealthAsync()`       | Publish message     |
| Kafka      | `CheckKafkaHealthAsync()`      | Produce message     |

---

## Module-Specific Implementations

### PostgreSQL / Citus

Executes a simple query to verify database connectivity:

```csharp
public async Task CheckPostgresqlHealthAsync()
{
    var connectionString = _connectionManager.GetConnectionString();
    var stopwatch = new Stopwatch();

    using (var connection = new NpgsqlConnection(connectionString))
    {
        stopwatch.Start();
        await connection.OpenAsync();

        using (var command = new NpgsqlCommand("SELECT 1", connection))
        {
            await command.ExecuteScalarAsync();
        }

        stopwatch.Stop();
        _logger.LogInformation(
            "PostgreSQL ping successful: {TotalMilliseconds} ms",
            stopwatch.Elapsed.TotalMilliseconds);
    }
}
```

### Redis

Uses `PingAsync` for minimal latency checking:

```csharp
public async Task CheckRedisHealthAsync()
{
    var connection = _redisConnectionManager.GetConnection();
    var database = connection.GetDatabase();

    var pingResult = await database.PingAsync();

    _logger.LogInformation(
        "Redis ping successful: {TotalMilliseconds} ms",
        pingResult.TotalMilliseconds);
}
```

### MongoDB

Runs the `ping` database command:

```csharp
public async Task<bool> CheckMongoDbHealthAsync()
{
    try
    {
        var database = _connectionManager.GetDatabase();
        var command = new BsonDocument("ping", 1);
        var response = await database.RunCommandAsync<BsonDocument>(command);

        _logger.LogInformation("MongoDB health check successful: {Response}", response);
        return true;
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "MongoDB health check failed");
        return false;
    }
}
```

### InfluxDB

Uses the client's built-in ping method:

```csharp
public async Task CheckInfluxDbHealthAsync()
{
    var stopwatch = new Stopwatch();
    stopwatch.Start();

    using var client = InfluxDBClientFactory.Create(
        _connectionManager.GetConnectionString());

    var pingResult = await client.PingAsync();

    stopwatch.Stop();

    if (pingResult)
    {
        _logger.LogInformation(
            "InfluxDB ping successful: {TotalMilliseconds} ms",
            stopwatch.Elapsed.TotalMilliseconds);
    }
    else
    {
        _logger.LogWarning("InfluxDB ping failed.");
    }
}
```

### RabbitMQ

Publishes and retrieves a test message to verify full message flow:

```csharp
public async Task CheckRabbitmqHealthAsync()
{
    var exchangeConfig = new RabbitmqExchangeConfig
    {
        Name = "health-check",
        Type = ExchangeType.Direct,
        Durable = false,
        AutoDelete = true
    };

    var queueConfig = new RabbitmqQueueConfig
    {
        Name = "health-check.queue",
        Durable = false,
        Exclusive = false,
        AutoDelete = true
    };

    var queueBindConfig = new RabbitmqQueueBindConfig
    {
        Queue = "health-check.queue",
        Exchange = "health-check",
        RoutingKey = "health-check"
    };

    var stopwatch = new Stopwatch();
    stopwatch.Start();

    // Publish test message
    await _rabbitmqService.PublishMessageAsync(
        exchangeConfig, "health-check", "Health check message");

    // Retrieve test message
    var message = await _rabbitmqService.GetMessageAsync(
        exchangeConfig, queueConfig, queueBindConfig, true);

    stopwatch.Stop();
    _logger.LogInformation(
        "RabbitMQ ping successful: {TotalMilliseconds} ms",
        stopwatch.Elapsed.TotalMilliseconds);
}
```

### MQTT

Publishes a message to a health check topic:

```csharp
public async Task CheckMqttHealthAsync()
{
    var mqttClient = _mqttConnectionManager.GetMqttClient();

    if (mqttClient == null || !mqttClient.IsConnected)
    {
        await _mqttConnectionManager.ConnectAsync();
        mqttClient = _mqttConnectionManager.GetMqttClient();
    }

    var message = new MqttApplicationMessageBuilder()
        .WithTopic("mqtt-health-check")
        .WithPayload("Health check message")
        .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.ExactlyOnce)
        .WithRetainFlag(true)
        .Build();

    var result = await mqttClient.PublishAsync(message);

    if (result.ReasonCode == MqttClientPublishReasonCode.Success)
    {
        _logger.LogInformation("MQTT health check successful");
    }
    else
    {
        _logger.LogWarning("MQTT health check failed: {ReasonCode}", result.ReasonCode);
    }
}
```

### Kafka

Produces a message to a health check topic:

```csharp
public async Task CheckKafkaHealthAsync()
{
    var stopwatch = new Stopwatch();
    stopwatch.Start();

    using var producer = new ProducerBuilder<Null, string>(
        _kafkaConnectionManager.GetProducerConfig()).Build();

    var message = new Message<Null, string>
    {
        Value = "Health check message"
    };

    var result = await producer.ProduceAsync("kafka-health-check", message);

    stopwatch.Stop();
    _logger.LogInformation(
        "Kafka ping successful: {TotalMilliseconds} ms",
        stopwatch.Elapsed.TotalMilliseconds);
}
```

---

## Startup Health Checks

Run health checks at application startup to verify all connections:

```csharp
var app = builder.Build();

// Initialize connections
var postgresManager = app.Services.GetRequiredService<PostgresqlConnectionManager>();
await postgresManager.FetchSecret();

var redisManager = app.Services.GetRequiredService<RedisConnectionManager>();
await redisManager.FetchSecret();

// Run health checks
try
{
    var postgresHealth = app.Services.GetRequiredService<PostgresqlHealthChecker>();
    await postgresHealth.CheckPostgresqlHealthAsync();

    var redisHealth = app.Services.GetRequiredService<RedisHealthChecker>();
    await redisHealth.CheckRedisHealthAsync();

    app.Logger.LogInformation("All health checks passed");
}
catch (Exception ex)
{
    app.Logger.LogCritical(ex, "Health check failed, application cannot start");
    throw;
}

app.Run();
```

---

## ASP.NET Core Health Check Integration

Integrate with ASP.NET Core's health check system:

### Custom Health Check Implementation

```csharp
public class PostgresHealthCheck : IHealthCheck
{
    private readonly PostgresqlHealthChecker _healthChecker;

    public PostgresHealthCheck(PostgresqlHealthChecker healthChecker)
    {
        _healthChecker = healthChecker;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _healthChecker.CheckPostgresqlHealthAsync();
            return HealthCheckResult.Healthy("PostgreSQL is healthy");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "PostgreSQL is unhealthy",
                exception: ex);
        }
    }
}

public class RedisHealthCheck : IHealthCheck
{
    private readonly RedisHealthChecker _healthChecker;

    public RedisHealthCheck(RedisHealthChecker healthChecker)
    {
        _healthChecker = healthChecker;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _healthChecker.CheckRedisHealthAsync();
            return HealthCheckResult.Healthy("Redis is healthy");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                "Redis is unhealthy",
                exception: ex);
        }
    }
}
```

### Registration

```csharp
var builder = WebApplication.CreateBuilder(args);

// Add connection services
builder.Services.AddPostgresql(builder.Configuration);
builder.Services.AddRedis(builder.Configuration);

// Add health checks
builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgresql")
    .AddCheck<RedisHealthCheck>("redis");

var app = builder.Build();

// Map health check endpoint
app.MapHealthChecks("/health");

app.Run();
```

### Health Check Response

```bash
GET /health
```

```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.0234567",
  "entries": {
    "postgresql": {
      "status": "Healthy",
      "description": "PostgreSQL is healthy",
      "duration": "00:00:00.0123456"
    },
    "redis": {
      "status": "Healthy",
      "description": "Redis is healthy",
      "duration": "00:00:00.0045678"
    }
  }
}
```

---

## Generic Health Check Wrapper

Create a generic wrapper for all connection health checkers:

```csharp
public class ConnectionHealthCheck<TChecker> : IHealthCheck
{
    private readonly TChecker _checker;
    private readonly Func<TChecker, Task> _checkMethod;
    private readonly string _serviceName;

    public ConnectionHealthCheck(
        TChecker checker,
        Func<TChecker, Task> checkMethod,
        string serviceName)
    {
        _checker = checker;
        _checkMethod = checkMethod;
        _serviceName = serviceName;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _checkMethod(_checker);
            return HealthCheckResult.Healthy($"{_serviceName} is healthy");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy(
                $"{_serviceName} is unhealthy",
                exception: ex);
        }
    }
}
```

---

## Periodic Health Checks

Implement periodic health checks with a background service:

```csharp
public class PeriodicHealthCheckService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<PeriodicHealthCheckService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromMinutes(1);

    public PeriodicHealthCheckService(
        IServiceProvider services,
        ILogger<PeriodicHealthCheckService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();

                var postgresHealth = scope.ServiceProvider
                    .GetRequiredService<PostgresqlHealthChecker>();
                await postgresHealth.CheckPostgresqlHealthAsync();

                var redisHealth = scope.ServiceProvider
                    .GetRequiredService<RedisHealthChecker>();
                await redisHealth.CheckRedisHealthAsync();

                _logger.LogInformation("Periodic health check passed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Periodic health check failed");
                // Could trigger alerting here
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
}
```

---

## Health Check Metrics

Capture health check timing for metrics:

```csharp
public class MetricsHealthChecker
{
    private readonly PostgresqlHealthChecker _postgresChecker;
    private readonly IMetrics _metrics;  // Your metrics library

    public async Task CheckAndRecordAsync()
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await _postgresChecker.CheckPostgresqlHealthAsync();
            stopwatch.Stop();

            _metrics.RecordHistogram(
                "health_check_duration_ms",
                stopwatch.ElapsedMilliseconds,
                new[] { ("service", "postgresql"), ("status", "healthy") });
        }
        catch
        {
            stopwatch.Stop();

            _metrics.RecordHistogram(
                "health_check_duration_ms",
                stopwatch.ElapsedMilliseconds,
                new[] { ("service", "postgresql"), ("status", "unhealthy") });

            throw;
        }
    }
}
```

---

## Best Practices

### 1. Run at Startup

Always run health checks at startup to fail fast:

```csharp
await healthChecker.CheckHealthAsync();
```

### 2. Set Timeouts

Implement timeouts for health checks:

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
await healthChecker.CheckHealthAsync();
```

### 3. Use Separate Health Check Topics/Queues

For messaging systems, use dedicated resources:

- RabbitMQ: `health-check` exchange with `AutoDelete = true`
- MQTT: `mqtt-health-check` topic
- Kafka: `kafka-health-check` topic

### 4. Monitor Health Check Latency

Track timing to detect degradation before failures.

### 5. Circuit Breaker Pattern

Consider circuit breakers for health checks to prevent cascade failures.

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Best Practices](./13-best-practices.md) - Usage guidelines
