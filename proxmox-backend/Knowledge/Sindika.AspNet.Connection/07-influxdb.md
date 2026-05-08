# Sindika.AspNet.Connection - InfluxDB

## Overview

The InfluxDB module provides connection management for InfluxDB time-series databases in ASP.NET Core applications. It includes a service layer for write and query operations, secret management, and health checking.

## Namespace

```csharp
using Sindika.AspNet.Connection.InfluxDb;
```

## Components

| Class                       | Description                                 |
| --------------------------- | ------------------------------------------- |
| `InfluxDbSettings`          | Configuration model for InfluxDB connection |
| `InfluxDbConnectionManager` | Connection lifecycle and validation         |
| `InfluxDbService`           | Data operations (write, query)              |
| `InfluxDbHealthChecker`     | Connection health monitoring                |
| `InfluxDbSecret`            | Secret model with Token property            |

---

## Configuration

### appsettings.json

```json
{
  "InfluxDbSettings": {
    "Url": "http://localhost:8086",
    "Token": "your-influxdb-token",
    "Org": "your-organization",
    "Bucket": "your-bucket",
    "SecretManager": {
      "Provider": "",
      "SecretName": ""
    }
  }
}
```

### InfluxDbSettings Properties

| Property | Type   | Default | Description          |
| -------- | ------ | ------- | -------------------- |
| `Url`    | string | `""`    | InfluxDB server URL  |
| `Token`  | string | `""`    | Authentication token |
| `Org`    | string | `""`    | Organization name    |
| `Bucket` | string | `""`    | Default bucket name  |

---

## Service Registration

Register InfluxDB services in `Program.cs`:

```csharp
using Sindika.AspNet.Connection.InfluxDb;

var builder = WebApplication.CreateBuilder(args);

// Register InfluxDB services
builder.Services.AddInfluxDb(builder.Configuration);

var app = builder.Build();
```

### Registered Services

| Service                         | Lifetime  | Description           |
| ------------------------------- | --------- | --------------------- |
| `InfluxDbSettings`              | Options   | Configuration binding |
| `SecretManager<InfluxDbSecret>` | Singleton | Secret management     |
| `InfluxDbConnectionManager`     | Singleton | Connection management |
| `InfluxDbHealthChecker`         | Singleton | Health checking       |

---

## Initialization

Fetch secrets and validate connection at startup:

```csharp
var app = builder.Build();

// Fetch secrets and validate settings
var influxManager = app.Services.GetRequiredService<InfluxDbConnectionManager>();
await influxManager.FetchSecretAsync();

// Optional: Run health check
var healthChecker = app.Services.GetRequiredService<InfluxDbHealthChecker>();
await healthChecker.CheckInfluxDbHealthAsync();

app.Run();
```

---

## InfluxDbConnectionManager API

### Constructor

```csharp
public InfluxDbConnectionManager(
    IOptions<InfluxDbSettings> options,
    SecretManager<InfluxDbSecret> secretManager,
    ILogger<InfluxDbConnectionManager> logger)
```

### FetchSecretAsync

Fetch token from secret provider and validate settings:

```csharp
public async Task FetchSecretAsync()
```

### GetConnectionString

Get the connection string for InfluxDB client:

```csharp
public string GetConnectionString()
```

**Returns:** Connection string in format:

```
{Url}?org={Org}&bucket={Bucket}&token={Token}
```

---

## Settings Validation

| Setting  | Validation                |
| -------- | ------------------------- |
| `Url`    | Required, cannot be empty |
| `Token`  | Required, cannot be empty |
| `Org`    | Required, cannot be empty |
| `Bucket` | Required, cannot be empty |

---

## InfluxDbService API

### Constructor

```csharp
public InfluxDbService(
    InfluxDbConnectionManager connectionManager,
    ILogger<InfluxDbService> logger)
```

### GetClient

Get or create the InfluxDB client:

```csharp
public InfluxDBClient GetClient()
```

### WriteAsync

Write data to InfluxDB:

```csharp
public async Task WriteAsync(string org, string bucket, string record)
```

**Parameters:**

- `org`: Organization name
- `bucket`: Target bucket
- `record`: Line protocol format data

**Example:**

```csharp
var record = "temperature,location=room1 value=23.5";
await service.WriteAsync("my-org", "my-bucket", record);
```

### QueryAsync

Query data from InfluxDB:

```csharp
public async Task<List<FluxTable>> QueryAsync(string org, string query)
```

**Parameters:**

- `org`: Organization name
- `query`: Flux query string

**Returns:** List of `FluxTable` containing query results.

---

## Health Checking

### InfluxDbHealthChecker

Verifies InfluxDB connectivity using the ping endpoint:

```csharp
public async Task CheckInfluxDbHealthAsync()
{
    var pingResult = await client.PingAsync();
    if (pingResult)
    {
        _logger.LogInformation("InfluxDB ping successful: {TotalMilliseconds} ms",
            stopwatch.Elapsed.TotalMilliseconds);
    }
    else
    {
        _logger.LogWarning("InfluxDB ping failed.");
    }
}
```

---

## InfluxDbSecret

The secret class includes a Token property:

```csharp
public class InfluxDbSecret : DatabaseSecret
{
    public string Token { get; set; } = string.Empty;
}
```

---

## Usage Examples

### Writing Time-Series Data

```csharp
public class SensorDataService
{
    private readonly InfluxDbService _influxService;

    public SensorDataService(InfluxDbService influxService)
    {
        _influxService = influxService;
    }

    public async Task RecordTemperatureAsync(string sensorId, double temperature)
    {
        // Line protocol format: measurement,tag=value field=value timestamp
        var record = $"temperature,sensor_id={sensorId} value={temperature}";
        await _influxService.WriteAsync("my-org", "sensor-data", record);
    }

    public async Task RecordMultipleMetricsAsync(string sensorId, double temp, double humidity)
    {
        var record = $"environment,sensor_id={sensorId} temperature={temp},humidity={humidity}";
        await _influxService.WriteAsync("my-org", "sensor-data", record);
    }
}
```

### Querying Data

```csharp
public class AnalyticsService
{
    private readonly InfluxDbService _influxService;

    public AnalyticsService(InfluxDbService influxService)
    {
        _influxService = influxService;
    }

    public async Task<List<double>> GetRecentTemperaturesAsync(string sensorId, int hours = 24)
    {
        var query = $@"
            from(bucket: ""sensor-data"")
            |> range(start: -{hours}h)
            |> filter(fn: (r) => r._measurement == ""temperature"")
            |> filter(fn: (r) => r.sensor_id == ""{sensorId}"")
            |> filter(fn: (r) => r._field == ""value"")
        ";

        var tables = await _influxService.QueryAsync("my-org", query);
        var temperatures = new List<double>();

        foreach (var table in tables)
        {
            foreach (var record in table.Records)
            {
                if (record.GetValue() is double value)
                {
                    temperatures.Add(value);
                }
            }
        }

        return temperatures;
    }

    public async Task<double?> GetAverageTemperatureAsync(string sensorId, int hours = 24)
    {
        var query = $@"
            from(bucket: ""sensor-data"")
            |> range(start: -{hours}h)
            |> filter(fn: (r) => r._measurement == ""temperature"")
            |> filter(fn: (r) => r.sensor_id == ""{sensorId}"")
            |> filter(fn: (r) => r._field == ""value"")
            |> mean()
        ";

        var tables = await _influxService.QueryAsync("my-org", query);

        foreach (var table in tables)
        {
            foreach (var record in table.Records)
            {
                return record.GetValue() as double?;
            }
        }

        return null;
    }
}
```

### Using InfluxDBClient Directly

```csharp
public class AdvancedInfluxService
{
    private readonly InfluxDbService _influxService;

    public AdvancedInfluxService(InfluxDbService influxService)
    {
        _influxService = influxService;
    }

    public async Task WritePointsAsync(List<Measurement> measurements)
    {
        var client = _influxService.GetClient();
        using var writeApi = client.GetWriteApi();

        foreach (var measurement in measurements)
        {
            var point = PointData
                .Measurement("sensor_reading")
                .Tag("sensor_id", measurement.SensorId)
                .Tag("location", measurement.Location)
                .Field("value", measurement.Value)
                .Timestamp(measurement.Timestamp, WritePrecision.Ms);

            writeApi.WritePoint(point, "sensor-data", "my-org");
        }
    }
}
```

---

## Line Protocol Format

InfluxDB uses line protocol for writing data:

```
<measurement>,<tag_key>=<tag_value> <field_key>=<field_value> <timestamp>
```

**Examples:**

```
# Basic measurement
temperature value=23.5

# With tags
temperature,location=room1,sensor=temp01 value=23.5

# Multiple fields
sensor_data,device=sensor01 temperature=23.5,humidity=45.2

# With timestamp (nanoseconds)
temperature,location=room1 value=23.5 1609459200000000000
```

---

## Complete Example

```csharp
// Program.cs
using Sindika.AspNet.Connection.InfluxDb;

var builder = WebApplication.CreateBuilder(args);

// Add InfluxDB services
builder.Services.AddInfluxDb(builder.Configuration);
builder.Services.AddScoped<SensorDataService>();
builder.Services.AddScoped<AnalyticsService>();

var app = builder.Build();

// Initialize InfluxDB
var influxManager = app.Services.GetRequiredService<InfluxDbConnectionManager>();
await influxManager.FetchSecretAsync();

// Verify connection
var healthChecker = app.Services.GetRequiredService<InfluxDbHealthChecker>();
await healthChecker.CheckInfluxDbHealthAsync();

app.MapPost("/sensors/{sensorId}/temperature", async (
    string sensorId,
    double value,
    SensorDataService service) =>
{
    await service.RecordTemperatureAsync(sensorId, value);
    return Results.Ok();
});

app.MapGet("/sensors/{sensorId}/temperatures", async (
    string sensorId,
    int hours,
    AnalyticsService analytics) =>
{
    var temperatures = await analytics.GetRecentTemperaturesAsync(sensorId, hours);
    return Results.Ok(temperatures);
});

app.Run();
```

---

## Related Documentation

- [Architecture](./02-architecture.md) - Core design patterns
- [Secret Management](./11-secret-management.md) - Credential management
- [Health Checks](./12-health-checks.md) - Health monitoring
- [Best Practices](./13-best-practices.md) - Usage guidelines
