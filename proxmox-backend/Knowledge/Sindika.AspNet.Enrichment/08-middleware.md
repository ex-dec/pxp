# Middleware

The library provides two ASP.NET Core middleware classes that integrate the enrichment pipeline into the HTTP request processing pipeline. Both middleware classes store enriched data in `HttpContext.Items["EnrichedData"]`.

---

## EnrichmentMiddleware

The standard middleware that processes each request individually through the enrichment pipeline.

**Namespace:** `Sindika.AspNet.Enrichment.Enrichment.Middleware`

### Class Definition

```csharp
public class EnrichmentMiddleware
{
    public EnrichmentMiddleware(RequestDelegate next, ILogger<EnrichmentMiddleware> logger);
    public async Task InvokeAsync(HttpContext context);
}
```

### Constructor Parameters

| Parameter | Type                            | Description                                                                                 |
| --------- | ------------------------------- | ------------------------------------------------------------------------------------------- |
| `next`    | `RequestDelegate`               | The next middleware in the pipeline. Required; throws `ArgumentNullException` if `null`.    |
| `logger`  | `ILogger<EnrichmentMiddleware>` | Logger for recording enrichment events. Required; throws `ArgumentNullException` if `null`. |

### `InvokeAsync` Method

**Signature:**

```csharp
public async Task InvokeAsync(HttpContext context)
```

**Behavior:**

1. Validates that `context` is not `null`.
2. Resolves `EnrichmentManager` from `context.RequestServices` (scoped service).
3. Calls `enrichmentManager.EnrichAsync(context)` to execute the pipeline.
4. Stores the returned dictionary in `context.Items["EnrichedData"]`.
5. Logs `"Request enrichment completed successfully."` at `Information` level.
6. Calls `_next(context)` to pass the request to the next middleware.

**Error Handling:**

- If an exception occurs during enrichment (e.g., a critical enricher failure), it is logged at `Error` level and **re-thrown**, allowing upstream error-handling middleware to catch it.

### Registration

```csharp
var app = builder.Build();

// Register the enrichment middleware
app.UseMiddleware<EnrichmentMiddleware>();

// ... other middleware and endpoints
app.Run();
```

### Middleware Order Considerations

Place `EnrichmentMiddleware` **before** any middleware or endpoints that need access to the enriched data:

```csharp
var app = builder.Build();

// Authentication middleware (runs first)
app.UseAuthentication();
app.UseAuthorization();

// Enrichment middleware (runs after auth, so UserInformationEnricher can access user claims)
app.UseMiddleware<EnrichmentMiddleware>();

// Your endpoints (have access to enriched data)
app.MapControllers();

app.Run();
```

> **Tip:** If you want `UserInformationEnricher` to capture authenticated user claims, ensure `UseAuthentication()` and `UseAuthorization()` are called **before** the enrichment middleware.

---

## BatchEnrichmentMiddleware

The batch middleware that queues incoming requests and processes them in configurable batches for high-throughput scenarios.

**Namespace:** `Sindika.AspNet.Enrichment.Enrichment.Middleware`

### Class Definition

```csharp
public class BatchEnrichmentMiddleware
{
    public BatchEnrichmentMiddleware(
        RequestDelegate next,
        ILogger<BatchEnrichmentMiddleware> logger,
        IOptions<EnrichmentSettings> settings);

    public async Task InvokeAsync(HttpContext context);
}
```

### Constructor Parameters

| Parameter  | Type                                 | Description                                                   |
| ---------- | ------------------------------------ | ------------------------------------------------------------- |
| `next`     | `RequestDelegate`                    | The next middleware in the pipeline. Required.                |
| `logger`   | `ILogger<BatchEnrichmentMiddleware>` | Logger instance. Required.                                    |
| `settings` | `IOptions<EnrichmentSettings>`       | Configuration including `BatchProcessing` settings. Required. |

### `InvokeAsync` Method

**Behavior:**

1. Checks if the queue exceeds `MaxQueueSize` — if so, returns HTTP **429 Too Many Requests**.
2. Creates a `TaskCompletionSource<object?>` for the request.
3. Enqueues the request context and its TCS into the static `ConcurrentQueue`.
4. If the queue reaches `MaxBatchSize`, triggers immediate batch processing.
5. The request **awaits** the `TaskCompletionSource` until its batch is processed.
6. On completion, stores the result in `context.Items["EnrichedData"]`.
7. Calls `_next(context)`.

### Internal Mechanisms

- **Static Queue:** `ConcurrentQueue<(HttpContext Context, TaskCompletionSource<object?> Tcs)>` — shared across all requests.
- **Timer:** A `Timer` fires at `BatchIntervalMilliseconds` intervals to trigger processing.
- **Semaphore:** `SemaphoreSlim` initialized with `MaxConcurrentBatches` to limit parallel batch processing.
- **Batch Processing:** Dequeues up to `MaxBatchSize` items, processes each via `EnrichmentManager.EnrichAsync()`, and sets the result on the corresponding `TaskCompletionSource`.

### Registration

```csharp
var app = builder.Build();

// Use batch enrichment middleware instead of standard middleware
app.UseMiddleware<BatchEnrichmentMiddleware>();

app.Run();
```

---

## Choosing the Right Middleware

| Feature          | `EnrichmentMiddleware`     | `BatchEnrichmentMiddleware`         |
| ---------------- | -------------------------- | ----------------------------------- |
| Processing model | Per-request                | Batch (queued)                      |
| Latency          | Low (immediate processing) | Higher (waits for batch)            |
| Throughput       | Standard                   | Higher under heavy load             |
| Rate limiting    | None                       | HTTP 429 when queue is full         |
| Configuration    | Minimal                    | Requires `BatchProcessing` settings |
| Recommended use  | Most applications          | High-throughput APIs                |

### Decision Guide

- **Use `EnrichmentMiddleware`** when:
  - You need low-latency per-request enrichment.
  - Your application has moderate traffic.
  - Simplicity is preferred.

- **Use `BatchEnrichmentMiddleware`** when:
  - Your application handles a high volume of concurrent requests.
  - You want to control resource usage via batch size and concurrency limits.
  - You need built-in rate limiting (HTTP 429).

---

## Accessing Enriched Data Downstream

Both middleware classes store data in the same location:

```csharp
// In a controller
[ApiController]
[Route("api/[controller]")]
public class MyController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var enrichedData = HttpContext.Items["EnrichedData"] as Dictionary<string, object>;

        if (enrichedData == null)
            return StatusCode(500, "Enrichment data not available");

        var requestId = enrichedData.GetValueOrDefault("RequestId");
        var correlationId = enrichedData.GetValueOrDefault("CorrelationId");

        return Ok(new
        {
            RequestId = requestId,
            CorrelationId = correlationId,
            AllData = enrichedData
        });
    }
}

// In a minimal API endpoint
app.MapGet("/data", (HttpContext context) =>
{
    var enrichedData = context.Items["EnrichedData"] as Dictionary<string, object>;
    return Results.Ok(enrichedData);
});
```
