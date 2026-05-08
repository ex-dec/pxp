# Configuration

The enrichment pipeline is configured through the `EnrichmentSettings` class, which is bound from `appsettings.json` using the ASP.NET Core Options pattern.

---

## Configuration Classes

### `EnrichmentSettings`

**Namespace:** `Sindika.AspNet.Enrichment.Configuration`

| Property                     | Type                      | Default         | Description                                                                                                     |
| ---------------------------- | ------------------------- | --------------- | --------------------------------------------------------------------------------------------------------------- |
| `EnabledEnrichers`           | `List<string>`            | `new()` (empty) | List of enricher names to execute. Only enrichers whose `Name` property matches an entry in this list will run. |
| `MaxRetries`                 | `int`                     | `3`             | Maximum number of retry attempts for each enricher when a transient failure occurs.                             |
| `RetryBaseDelayMilliseconds` | `int`                     | `100`           | Base delay in milliseconds for exponential backoff retry policy. Actual delay = `BaseDelay * 2^(attempt-1)`.    |
| `EnableDebugLogging`         | `bool`                    | `false`         | When `true`, logs each enriched key-value pair at `Debug` level after pipeline execution.                       |
| `BatchProcessing`            | `BatchProcessingSettings` | `new()`         | Nested configuration for the batch enrichment middleware.                                                       |

### `BatchProcessingSettings`

| Property                    | Type  | Default | Description                                                                                       |
| --------------------------- | ----- | ------- | ------------------------------------------------------------------------------------------------- |
| `MaxBatchSize`              | `int` | `10`    | Maximum number of requests processed in a single batch.                                           |
| `MaxQueueSize`              | `int` | `100`   | Maximum number of requests that can be queued. Requests exceeding this limit receive HTTP 429.    |
| `MaxConcurrentBatches`      | `int` | `3`     | Maximum number of batches that can be processed simultaneously (controlled by a `SemaphoreSlim`). |
| `BatchIntervalMilliseconds` | `int` | `10`    | Timer interval in milliseconds that triggers batch processing regardless of queue size.           |

---

## JSON Configuration

### Full Configuration Example

```json
{
  "EnrichmentSettings": {
    "EnabledEnrichers": [
      "RequestId",
      "CorrelationId",
      "RequestUrl",
      "ClientIp",
      "RequestTime",
      "ClientInfo",
      "UserInformation",
      "MachineInformation",
      "HttpHeader",
      "QueryParameter",
      "UserAgent"
    ],
    "MaxRetries": 3,
    "RetryBaseDelayMilliseconds": 100,
    "EnableDebugLogging": true,
    "BatchProcessing": {
      "MaxBatchSize": 15,
      "MaxQueueSize": 200,
      "MaxConcurrentBatches": 5,
      "BatchIntervalMilliseconds": 100
    }
  }
}
```

### Minimal Configuration (Only Essential Enrichers)

```json
{
  "EnrichmentSettings": {
    "EnabledEnrichers": ["RequestId", "CorrelationId", "ClientIp"],
    "MaxRetries": 2,
    "EnableDebugLogging": false
  }
}
```

### Production-Optimized Configuration

```json
{
  "EnrichmentSettings": {
    "EnabledEnrichers": [
      "RequestId",
      "CorrelationId",
      "RequestUrl",
      "ClientIp",
      "RequestTime",
      "UserInformation"
    ],
    "MaxRetries": 1,
    "RetryBaseDelayMilliseconds": 50,
    "EnableDebugLogging": false,
    "BatchProcessing": {
      "MaxBatchSize": 50,
      "MaxQueueSize": 500,
      "MaxConcurrentBatches": 10,
      "BatchIntervalMilliseconds": 50
    }
  }
}
```

---

## Valid Enricher Names

The `EnabledEnrichers` list must use the exact `Name` property value from each enricher class:

| Enricher Class               | `Name` Value           |
| ---------------------------- | ---------------------- |
| `RequestIdEnricher`          | `"RequestId"`          |
| `CorrelationIdEnricher`      | `"CorrelationId"`      |
| `RequestUrlEnricher`         | `"RequestUrl"`         |
| `ClientIpEnricher`           | `"ClientIp"`           |
| `RequestTimeEnricher`        | `"RequestTime"`        |
| `ClientInfoEnricher`         | `"ClientInfo"`         |
| `UserInformationEnricher`    | `"UserInformation"`    |
| `MachineInformationEnricher` | `"MachineInformation"` |
| `HttpHeaderEnricher`         | `"HttpHeader"`         |
| `QueryParameterEnricher`     | `"QueryParameter"`     |
| `UserAgentEnricher`          | `"UserAgent"`          |

> **Important:** If a custom enricher is registered but its `Name` is not listed in `EnabledEnrichers`, it will **not** be executed.

---

## Binding in `Program.cs`

```csharp
using Sindika.AspNet.Enrichment.Configuration;

// Bind the "EnrichmentSettings" section from appsettings.json
builder.Services.Configure<EnrichmentSettings>(
    builder.Configuration.GetSection("EnrichmentSettings")
);
```

The `EnrichmentManager` constructor receives `IOptions<EnrichmentSettings>` via dependency injection, which provides the bound configuration.

---

## Retry Policy Behavior

The retry policy is configured via `MaxRetries` and `RetryBaseDelayMilliseconds`:

| Retry Attempt | Delay Formula     | Example (Base = 100ms) |
| ------------- | ----------------- | ---------------------- |
| 1st retry     | `BaseDelay * 2^0` | 100ms                  |
| 2nd retry     | `BaseDelay * 2^1` | 200ms                  |
| 3rd retry     | `BaseDelay * 2^2` | 400ms                  |

- Retries are applied **per enricher**, not globally.
- Each retry is logged at `Warning` level.
- If all retries are exhausted for a **non-critical** enricher, the error is logged and the pipeline continues.
- If all retries are exhausted for a **critical** enricher (`IsCritical = true`), an `AggregateException` is thrown.

---

## Environment-Specific Configuration

Use ASP.NET Core's built-in configuration layering to override settings per environment:

### `appsettings.Development.json`

```json
{
  "EnrichmentSettings": {
    "EnableDebugLogging": true,
    "MaxRetries": 1
  }
}
```

### `appsettings.Production.json`

```json
{
  "EnrichmentSettings": {
    "EnableDebugLogging": false,
    "MaxRetries": 3,
    "RetryBaseDelayMilliseconds": 200
  }
}
```
