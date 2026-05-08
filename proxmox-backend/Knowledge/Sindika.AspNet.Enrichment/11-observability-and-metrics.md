# Observability and Metrics

The library includes a built-in metrics system for tracking enricher execution performance, success rates, and error rates.

---

## EnrichmentMetrics

**Namespace:** `Sindika.AspNet.Enrichment.Metrics`

A static utility class that provides thread-safe metrics tracking for enrichers using `ConcurrentDictionary` collections.

### Internal Storage

| Field              | Type                                      | Purpose                                    |
| ------------------ | ----------------------------------------- | ------------------------------------------ |
| `_executionTimers` | `ConcurrentDictionary<string, Stopwatch>` | Active execution timers per enricher name  |
| `_errorCounts`     | `ConcurrentDictionary<string, int>`       | Cumulative error count per enricher name   |
| `_successCounts`   | `ConcurrentDictionary<string, int>`       | Cumulative success count per enricher name |

---

### Methods

#### `StartExecutionTimer(string enricherName)`

Starts a `Stopwatch` for the specified enricher. Used to measure execution duration.

```csharp
public static void StartExecutionTimer(string enricherName)
```

**Behavior:**

- Creates and starts a new `Stopwatch` if one does not already exist for the given enricher name.
- If a timer already exists for this enricher, the call is ignored (no-op).

---

#### `StopExecutionTimer(string enricherName, ILogger logger)`

Stops the execution timer for the specified enricher and logs the elapsed time.

```csharp
public static void StopExecutionTimer(string enricherName, ILogger logger)
```

**Behavior:**

- Removes and stops the `Stopwatch` for the given enricher name.
- Logs: `"Enricher {EnricherName} executed in {ElapsedMilliseconds}ms"` at `Information` level.
- If no timer exists for the enricher, the call is a no-op.

---

#### `IncrementSuccessCount(string enricherName)`

Increments the success counter for the specified enricher.

```csharp
public static void IncrementSuccessCount(string enricherName)
```

**Behavior:** Atomically adds 1 to the success count for the enricher using `AddOrUpdate`.

---

#### `IncrementErrorCount(string enricherName)`

Increments the error counter for the specified enricher.

```csharp
public static void IncrementErrorCount(string enricherName)
```

**Behavior:** Atomically adds 1 to the error count for the enricher using `AddOrUpdate`.

---

#### `GetMetricsSummary()`

Retrieves a summary of all tracked metrics across all enrichers.

```csharp
public static Dictionary<string, EnricherMetrics> GetMetricsSummary()
```

**Returns:** A dictionary mapping enricher names to their `EnricherMetrics` (success and error counts).

---

#### `ResetMetrics()`

Resets all tracked metrics (execution timers, success counts, and error counts).

```csharp
public static void ResetMetrics()
```

**Behavior:** Clears all three internal `ConcurrentDictionary` collections.

---

## EnricherMetrics

**Namespace:** `Sindika.AspNet.Enrichment.Metrics`

A model class representing the metrics for a specific enricher.

```csharp
public class EnricherMetrics
{
    /// <summary>
    /// Gets or sets the number of successful executions.
    /// </summary>
    public int SuccessCount { get; set; }

    /// <summary>
    /// Gets or sets the number of errors.
    /// </summary>
    public int ErrorCount { get; set; }
}
```

---

## Usage Examples

### Tracking Enricher Performance

```csharp
using Sindika.AspNet.Enrichment.Metrics;

// Before enricher execution
EnrichmentMetrics.StartExecutionTimer("RequestId");

try
{
    var result = await enricher.EnrichAsync(context);
    EnrichmentMetrics.IncrementSuccessCount("RequestId");
}
catch (Exception)
{
    EnrichmentMetrics.IncrementErrorCount("RequestId");
}
finally
{
    EnrichmentMetrics.StopExecutionTimer("RequestId", logger);
}
```

### Exposing Metrics via an Endpoint

```csharp
app.MapGet("/metrics/enrichment", () =>
{
    var summary = EnrichmentMetrics.GetMetricsSummary();
    return Results.Ok(summary);
});
```

**Sample response:**

```json
{
  "RequestId": {
    "successCount": 1523,
    "errorCount": 2
  },
  "CorrelationId": {
    "successCount": 1523,
    "errorCount": 0
  },
  "ClientInfo": {
    "successCount": 1520,
    "errorCount": 5
  }
}
```

### Periodic Metrics Reset

```csharp
// Reset metrics every hour
var timer = new Timer(_ =>
{
    var summary = EnrichmentMetrics.GetMetricsSummary();
    logger.LogInformation("Enrichment metrics before reset: {@Summary}", summary);
    EnrichmentMetrics.ResetMetrics();
}, null, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
```

> **Note:** `EnrichmentMetrics` is a static class with global state. It tracks metrics across all requests in the application lifecycle. Call `ResetMetrics()` periodically or at application boundaries if needed.
