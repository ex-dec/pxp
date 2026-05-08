# Sindika.AspNet.Connection - MQTT

## Overview

The MQTT module provides connection management for MQTT brokers in ASP.NET Core applications. It supports TLS connections, automatic reconnection with retry logic, and provides `IMqttClient` access for IoT messaging scenarios.

## Namespace

```csharp
using Sindika.AspNet.Connection.Mqtt;
```

## Components

| Class                   | Description                                      |
| ----------------------- | ------------------------------------------------ |
| `MqttSettings`          | Configuration model for MQTT connection          |
| `MqttConnectionManager` | Connection lifecycle with `IMqttClient` provider |
| `MqttHealthChecker`     | Connection health monitoring                     |
| `MqttSecret`            | Secret model extending `DatabaseSecret`          |

---

## Configuration

### appsettings.json

```json
{
  "MqttSettings": {
    "BrokerAddress": "localhost",
    "BrokerPort": 1883,
    "ClientId": "my-client",
    "Username": "",
    "Password": "",
    "UseTls": false,
    "KeepAlivePeriod": 60,
    "ReconnectDelay": 5,
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  }
}
```

### MqttSettings Properties

| Property          | Type   | Default | Description                   |
| ----------------- | ------ | ------- | ----------------------------- |
| `BrokerAddress`   | string | `""`    | MQTT broker hostname          |
| `BrokerPort`      | int    | `1883`  | MQTT broker port              |
| `ClientId`        | string | `""`    | Client identifier             |
| `Username`        | string | `""`    | Authentication username       |
| `Password`        | string | `""`    | Authentication password       |
| `UseTls`          | bool   | `false` | Enable TLS/SSL                |
| `KeepAlivePeriod` | int    | `60`    | Keep-alive interval (seconds) |
| `ReconnectDelay`  | int    | `5`     | Reconnection delay (seconds)  |

### Common MQTT Ports

| Port   | Description                  |
| ------ | ---------------------------- |
| `1883` | Standard MQTT (unencrypted)  |
| `8883` | MQTT over TLS                |
| `8083` | MQTT over WebSocket          |
| `8084` | MQTT over WebSocket with TLS |

---

## Service Registration

Register MQTT services in `Program.cs`:

```csharp
using Sindika.AspNet.Connection.Mqtt;

var builder = WebApplication.CreateBuilder(args);

// Register MQTT services
builder.Services.AddMQTT(builder.Configuration);

var app = builder.Build();
```

### Registered Services

| Service                 | Lifetime  | Description           |
| ----------------------- | --------- | --------------------- |
| `MqttSettings`          | Options   | Configuration binding |
| `MqttConnectionManager` | Singleton | Connection management |
| `MqttHealthChecker`     | Singleton | Health checking       |

---

## Initialization

Fetch secrets and establish connection at startup:

```csharp
var app = builder.Build();

// Fetch secrets and initialize client
var mqttManager = app.Services.GetRequiredService<MqttConnectionManager>();
await mqttManager.FetchSecret();

// Connect to broker
await mqttManager.ConnectAsync();

// Optional: Run health check
var healthChecker = app.Services.GetRequiredService<MqttHealthChecker>();
await healthChecker.CheckMqttHealthAsync();

app.Run();
```

---

## MqttConnectionManager API

### Constructor

```csharp
public MqttConnectionManager(
    IOptions<MqttSettings> mqttSettings,
    SecretManager<MqttSecret> mqttSecretManager,
    ILogger<MqttConnectionManager> logger)
```

### FetchSecret

Fetch credentials, validate settings, and initialize the MQTT client:

```csharp
public async Task FetchSecret()
```

**Behavior:**

- Fetches credentials from secret provider (if configured)
- Validates settings
- Initializes `IMqttClient` with configuration

### ConnectAsync

Connect to the MQTT broker:

```csharp
public async Task ConnectAsync()
```

**Features:**

- 3 retry attempts
- 5-second delay between retries
- Handles `NotAuthorized` errors specifically

**Throws:**

- `InvalidOperationException`: If client is not initialized
- `MqttConnectingFailedException`: After all retry attempts fail

### DisconnectAsync

Disconnect from the MQTT broker:

```csharp
public async Task DisconnectAsync()
```

### GetMqttClient

Get the MQTT client instance:

```csharp
public IMqttClient? GetMqttClient()
```

**Returns:** The `IMqttClient` instance, or `null` if not initialized.

---

## Settings Validation

| Setting         | Validation                |
| --------------- | ------------------------- |
| `BrokerAddress` | Required, cannot be empty |
| `ClientId`      | Required, cannot be empty |
| `BrokerPort`    | Required, must be > 0     |

---

## Client Configuration

The MQTT client is configured with:

```csharp
var builder = new MqttClientOptionsBuilder()
    .WithClientId($"{ClientId}-{Guid.NewGuid()}")  // Unique client ID
    .WithTcpServer(BrokerAddress, BrokerPort)
    .WithKeepAlivePeriod(TimeSpan.FromSeconds(KeepAlivePeriod));

// Credentials (if provided)
if (!string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password))
    builder.WithCredentials(Username, Password);

// TLS (if enabled)
if (UseTls)
    builder.WithTlsOptions(new MqttClientTlsOptions
    {
        UseTls = true,
        AllowUntrustedCertificates = false
    });
```

> **Note:** Client ID is made unique by appending a GUID to prevent conflicts when running multiple instances.

---

## Health Checking

### MqttHealthChecker

Verifies MQTT connectivity by publishing a test message:

```csharp
public async Task CheckMqttHealthAsync()
{
    var mqttClient = _mqttConnectionManager.GetMqttClient();

    if (mqttClient == null || !mqttClient.IsConnected)
    {
        await _mqttConnectionManager.ConnectAsync();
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
}
```

---

## Usage Examples

### Publishing Messages

```csharp
public class IoTPublisherService
{
    private readonly MqttConnectionManager _mqttManager;
    private readonly ILogger<IoTPublisherService> _logger;

    public IoTPublisherService(
        MqttConnectionManager mqttManager,
        ILogger<IoTPublisherService> logger)
    {
        _mqttManager = mqttManager;
        _logger = logger;
    }

    public async Task PublishSensorDataAsync(string topic, object data)
    {
        var client = _mqttManager.GetMqttClient();

        if (client == null || !client.IsConnected)
        {
            await _mqttManager.ConnectAsync();
            client = _mqttManager.GetMqttClient();
        }

        var payload = JsonSerializer.Serialize(data);

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();

        var result = await client!.PublishAsync(message);

        _logger.LogInformation(
            "Published to {Topic}: {ReasonCode}",
            topic,
            result.ReasonCode);
    }
}
```

### Subscribing to Topics

```csharp
public class IoTSubscriberService : BackgroundService
{
    private readonly MqttConnectionManager _mqttManager;
    private readonly ILogger<IoTSubscriberService> _logger;

    public IoTSubscriberService(
        MqttConnectionManager mqttManager,
        ILogger<IoTSubscriberService> logger)
    {
        _mqttManager = mqttManager;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var client = _mqttManager.GetMqttClient();

        if (client == null)
        {
            _logger.LogError("MQTT client not initialized");
            return;
        }

        // Setup message handler
        client.ApplicationMessageReceivedAsync += async args =>
        {
            var topic = args.ApplicationMessage.Topic;
            var payload = Encoding.UTF8.GetString(args.ApplicationMessage.PayloadSegment);

            _logger.LogInformation(
                "Received on {Topic}: {Payload}",
                topic,
                payload);

            await ProcessMessageAsync(topic, payload);
        };

        // Subscribe to topics
        await client.SubscribeAsync(new MqttTopicFilterBuilder()
            .WithTopic("sensors/#")
            .WithExactlyOnceQoS()
            .Build());

        _logger.LogInformation("Subscribed to sensors/#");

        // Keep running
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task ProcessMessageAsync(string topic, string payload)
    {
        // Process sensor data
        await Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await _mqttManager.DisconnectAsync();
        await base.StopAsync(cancellationToken);
    }
}
```

### Using with IoT Sensors

```csharp
public class SensorManager
{
    private readonly MqttConnectionManager _mqttManager;

    public SensorManager(MqttConnectionManager mqttManager)
    {
        _mqttManager = mqttManager;
    }

    public async Task SendTemperatureReadingAsync(string deviceId, double temperature)
    {
        var client = _mqttManager.GetMqttClient();

        if (client == null || !client.IsConnected)
        {
            await _mqttManager.ConnectAsync();
            client = _mqttManager.GetMqttClient();
        }

        var data = new
        {
            DeviceId = deviceId,
            Temperature = temperature,
            Timestamp = DateTime.UtcNow
        };

        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"devices/{deviceId}/temperature")
            .WithPayload(JsonSerializer.Serialize(data))
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .WithRetainFlag(false)
            .Build();

        await client!.PublishAsync(message);
    }
}
```

---

## Quality of Service Levels

| QoS Level | Name          | Description                          |
| --------- | ------------- | ------------------------------------ |
| 0         | At Most Once  | Fire and forget, no acknowledgment   |
| 1         | At Least Once | Acknowledged delivery, may duplicate |
| 2         | Exactly Once  | Guaranteed single delivery           |

```csharp
// QoS 0 - Best effort
.WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtMostOnce)

// QoS 1 - Acknowledged
.WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)

// QoS 2 - Guaranteed
.WithQualityOfServiceLevel(MqttQualityOfServiceLevel.ExactlyOnce)
```

---

## Complete Example

```csharp
// Program.cs
using Sindika.AspNet.Connection.Mqtt;

var builder = WebApplication.CreateBuilder(args);

// Add MQTT services
builder.Services.AddMQTT(builder.Configuration);
builder.Services.AddHostedService<IoTSubscriberService>();
builder.Services.AddScoped<IoTPublisherService>();

var app = builder.Build();

// Initialize MQTT
var mqttManager = app.Services.GetRequiredService<MqttConnectionManager>();
await mqttManager.FetchSecret();
await mqttManager.ConnectAsync();

// Verify connection
var healthChecker = app.Services.GetRequiredService<MqttHealthChecker>();
await healthChecker.CheckMqttHealthAsync();

app.MapPost("/devices/{deviceId}/publish", async (
    string deviceId,
    SensorData data,
    IoTPublisherService publisher) =>
{
    await publisher.PublishSensorDataAsync($"devices/{deviceId}/data", data);
    return Results.Ok();
});

app.Run();
```

---

## Graceful Shutdown

Ensure proper disconnection on application shutdown:

```csharp
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStopping.Register(async () =>
{
    var mqttManager = app.Services.GetRequiredService<MqttConnectionManager>();
    await mqttManager.DisconnectAsync();
});
```

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Health monitoring
- [Best Practices](./13-best-practices.md) - Usage guidelines
