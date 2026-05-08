# EnrichmentManager

The `EnrichmentManager` is the central orchestrator of the enrichment pipeline. It filters, orders, and concurrently executes enabled enrichers against an HTTP request, merging their results into a single dictionary.

---

## Class Definition

**Namespace:** `Sindika.AspNet.Enrichment.Enrichment.Managers`
**Lifetime:** Scoped (one instance per HTTP request)

```csharp
public class EnrichmentManager
{
    public EnrichmentManager(
        IEnumerable<IEnricher> enrichers,
        IOptions<EnrichmentSettings> settings,
        ILogger<EnrichmentManager> logger);

    public async Task<Dictionary<string, object>> EnrichAsync(HttpContext context);
}
```

---

## Constructor Parameters

| Parameter   | Type                           | Description                                                   |
| ----------- | ------------------------------ | ------------------------------------------------------------- |
| `enrichers` | `IEnumerable<IEnricher>`       | All registered `IEnricher` implementations (injected via DI). |
| `settings`  | `IOptions<EnrichmentSettings>` | The enrichment configuration bound from `appsettings.json`.   |
| `logger`    | `ILogger<EnrichmentManager>`   | Logger for pipeline execution events.                         |

All parameters are required. An `ArgumentNullException` is thrown if any is `null`.

---

## `EnrichAsync` Method

### Signature

```csharp
public async Task<Dictionary<string, object>> EnrichAsync(HttpContext context)
```

### Parameters

- `context` — The `HttpContext` of the current request. Throws `ArgumentNullException` if `null`.

### Return Value

- `Dictionary<string, object>` — The merged enriched data from all successfully executed enrichers.

### Execution Pipeline

```mermaid
flowchart TD
    A["EnrichAsync called"] --> B["Filter enrichers by EnabledEnrichers config"]
    B --> C{"Any enrichers enabled?"}
    C -- No --> D["Log info and return empty dictionary"]
    C -- Yes --> E["Sort enrichers by Priority ascending"]
    E --> F["Execute all enrichers concurrently via Task.WhenAll"]
    F --> G["Each enricher runs with Polly retry policy"]
    G --> H{"Enricher succeeded?"}
    H -- Yes --> I["Merge output into ConcurrentDictionary"]
    H -- No --> J{"Is enricher critical?"}
    J -- No --> K["Log warning, continue pipeline"]
    J -- Yes --> L["Log error, collect exception"]
    I --> M{"All enrichers done?"}
    K --> M
    L --> M
    M --> N{"Any critical failures?"}
    N -- Yes --> O["Throw AggregateException"]
    N -- No --> P{"Debug logging enabled?"}
    P -- Yes --> Q["Log each key-value pair"]
    P -- No --> R["Return merged dictionary"]
    Q --> R
```

### Step-by-Step Behavior

1. **Filter:** Only enrichers whose `Name` property appears in `EnrichmentSettings.EnabledEnrichers` are selected.
2. **Sort:** Filtered enrichers are ordered by `Priority` (ascending — lower values first).
3. **Execute concurrently:** All enabled enrichers are executed in parallel using `Task.WhenAll`.
4. **Retry policy:** Each enricher is wrapped in a Polly `AsyncRetryPolicy`:
   - Retries up to `MaxRetries` times.
   - Uses exponential backoff: delay = `RetryBaseDelayMilliseconds * 2^(attempt - 1)`.
   - Each retry is logged at `Warning` level.
5. **Merge results:** Each enricher's output dictionary is merged into a thread-safe `ConcurrentDictionary<string, object>`.
6. **Error handling:**
   - **Non-critical enricher failure:** Logged at `Warning` level; pipeline continues.
   - **Critical enricher failure:** Logged at `Error` level; exception is collected.
7. **Critical failure check:** If any critical enricher failed, an `AggregateException` is thrown with all collected exceptions.
8. **Debug logging:** If `EnableDebugLogging` is `true`, each key-value pair in the result is logged at `Debug` level.
9. **Return:** The final merged dictionary is returned.

---

## Retry Policy Details

The `EnrichmentManager` creates a Polly `AsyncRetryPolicy` in its constructor:

```csharp
_retryPolicy = Policy
    .Handle<Exception>()
    .WaitAndRetryAsync(
        _settings.MaxRetries,
        retryAttempt => TimeSpan.FromMilliseconds(
            _settings.RetryBaseDelayMilliseconds * Math.Pow(2, retryAttempt - 1)
        ),
        (exception, timeSpan, retryCount, context) =>
        {
            _logger.LogWarning(exception,
                "Retry {RetryCount} after {Delay}ms: {Message}",
                retryCount, timeSpan.TotalMilliseconds, exception.Message);
        });
```

**Retry schedule example** (with `MaxRetries = 3`, `RetryBaseDelayMilliseconds = 100`):

| Attempt   | Delay |
| --------- | ----- |
| 1st retry | 100ms |
| 2nd retry | 200ms |
| 3rd retry | 400ms |

---

## Usage

### Typical Usage via Middleware (Recommended)

The `EnrichmentMiddleware` automatically resolves `EnrichmentManager` from DI and calls `EnrichAsync`:

```csharp
// In Program.cs — this is all you need
app.UseMiddleware<EnrichmentMiddleware>();
```

### Direct Usage

You can also use `EnrichmentManager` directly if needed:

```csharp
app.Use(async (context, next) =>
{
    var enrichmentManager = context.RequestServices
        .GetRequiredService<EnrichmentManager>();

    var enrichedData = await enrichmentManager.EnrichAsync(context);
    context.Items["EnrichedData"] = enrichedData;

    await next.Invoke();
});
```

### Accessing Results

```csharp
app.MapGet("/data", (HttpContext context) =>
{
    var enrichedData = context.Items["EnrichedData"] as Dictionary<string, object>;

    // Access specific values
    var requestId = enrichedData?["RequestId"];
    var correlationId = enrichedData?["CorrelationId"];

    return Results.Ok(enrichedData);
});
```

---

## Error Handling

### Non-Critical Enricher Failure

```
[Warning] Enricher RequestTime failed. System.Exception: Transient error
```

The pipeline continues; other enrichers are unaffected.

### Critical Enricher Failure

```
[Error] Critical enricher CustomCritical failed. System.Exception: Fatal error
```

An `AggregateException` is thrown with the message: `"One or more critical enrichers failed."` All non-critical enrichers that succeeded will still have their data in the result dictionary.

### Handling AggregateException

```csharp
try
{
    var enrichedData = await enrichmentManager.EnrichAsync(context);
}
catch (AggregateException ex)
{
    foreach (var innerException in ex.InnerExceptions)
    {
        logger.LogError(innerException, "Critical enricher failure: {Message}",
            innerException.Message);
    }
}
```
