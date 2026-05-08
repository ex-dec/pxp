# Batch Processing

The library provides batch processing capabilities for high-throughput scenarios where individual per-request enrichment may be too costly. Batch processing queues incoming requests and processes them together, improving throughput under load.

---

## Components

| Class                       | Namespace                                         | Description                                                  |
| --------------------------- | ------------------------------------------------- | ------------------------------------------------------------ |
| `BatchEnrichmentManager`    | `Sindika.AspNet.Enrichment.Enrichment.Managers`   | Processes multiple `HttpContext` instances in parallel       |
| `BatchEnrichmentMiddleware` | `Sindika.AspNet.Enrichment.Enrichment.Middleware` | ASP.NET Core middleware that queues and batches requests     |
| `BatchResult`               | `Sindika.AspNet.Enrichment.Enrichment.Models`     | Result model for individual batch item processing            |
| `BatchProcessingSettings`   | `Sindika.AspNet.Enrichment.Configuration`         | Configuration for batch sizes, queue limits, and concurrency |

---

## BatchEnrichmentManager

Orchestrates enrichment across multiple HTTP contexts in parallel.

### Class Definition

```csharp
public class BatchEnrichmentManager
{
    public BatchEnrichmentManager(IEnumerable<IEnricher> enrichers);

    public async Task<Dictionary<HttpContext, Dictionary<string, object>>> EnrichBatchAsync(
        IEnumerable<HttpContext> contexts);
}
```

### Constructor

| Parameter   | Type                     | Description                                                                        |
| ----------- | ------------------------ | ---------------------------------------------------------------------------------- |
| `enrichers` | `IEnumerable<IEnricher>` | All registered enricher implementations. Throws `ArgumentNullException` if `null`. |

### `EnrichBatchAsync` Method

- **Input:** A collection of `HttpContext` instances to enrich.
- **Output:** A dictionary mapping each `HttpContext` to its enriched data.
- **Behavior:**
  - Uses `Parallel.ForEachAsync` to process each context concurrently.
  - For each context, all enrichers are executed **sequentially** (ordered by `Priority`).
  - If a **critical** enricher fails, throws `InvalidOperationException`.
  - If a **non-critical** enricher fails, the error is silently handled and processing continues.
  - Results are collected in a `ConcurrentDictionary` for thread safety.

### Usage Example

```csharp
var batchManager = new BatchEnrichmentManager(enrichers);

var contexts = new List<HttpContext>
{
    new DefaultHttpContext(),
    new DefaultHttpContext(),
    new DefaultHttpContext()
};

var results = await batchManager.EnrichBatchAsync(contexts);

foreach (var (context, enrichedData) in results)
{
    // Process each context's enriched data
    Console.WriteLine($"Keys: {string.Join(", ", enrichedData.Keys)}");
}
```

---

## BatchEnrichmentMiddleware

ASP.NET Core middleware that queues incoming requests and processes them in configurable batches.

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

### Configuration

The middleware is configured via `BatchProcessingSettings` (nested in `EnrichmentSettings`):

```json
{
  "EnrichmentSettings": {
    "BatchProcessing": {
      "MaxBatchSize": 15,
      "MaxQueueSize": 200,
      "MaxConcurrentBatches": 5,
      "BatchIntervalMilliseconds": 100
    }
  }
}
```

| Setting                     | Default | Description                                                  |
| --------------------------- | ------- | ------------------------------------------------------------ |
| `MaxBatchSize`              | `10`    | Maximum requests processed per batch                         |
| `MaxQueueSize`              | `100`   | Maximum queued requests; excess returns HTTP 429             |
| `MaxConcurrentBatches`      | `3`     | Maximum simultaneous batches (controlled by `SemaphoreSlim`) |
| `BatchIntervalMilliseconds` | `10`    | Timer interval triggering batch processing                   |

### Processing Flow

```mermaid
flowchart TD
    A["HTTP Request Arrives"] --> B{"Queue size >= MaxQueueSize?"}
    B -- Yes --> C["Return HTTP 429 Too Many Requests"]
    B -- No --> D["Enqueue request with TaskCompletionSource"]
    D --> E{"Queue size >= MaxBatchSize?"}
    E -- Yes --> F["Trigger batch processing"]
    E -- No --> G["Wait for timer trigger"]
    F --> H["Dequeue up to MaxBatchSize requests"]
    G --> H
    H --> I["Resolve EnrichmentManager per request"]
    I --> J["Execute enrichment via Task.WhenAll"]
    J --> K{"Success?"}
    K -- Yes --> L["Set TaskCompletionSource result"]
    K -- No --> M["Set TaskCompletionSource exception"]
    L --> N["Store result in HttpContext.Items EnrichedData"]
    N --> O["Call next middleware"]
```

### Key Behaviors

1. **Queue-based:** Uses a static `ConcurrentQueue` to collect incoming requests.
2. **Timer-triggered:** A `Timer` fires every `BatchIntervalMilliseconds` to process queued requests.
3. **Threshold-triggered:** If the queue reaches `MaxBatchSize`, batch processing is triggered immediately.
4. **Rate limiting:** If the queue exceeds `MaxQueueSize`, new requests receive HTTP 429 with the message `"Server is busy. Please try again later."`.
5. **Concurrency control:** A `SemaphoreSlim` limits the number of concurrent batch operations to `MaxConcurrentBatches`.
6. **Result delivery:** Each request waits on a `TaskCompletionSource<object?>` until its batch is processed.

### Registration

```csharp
// In Program.cs
app.UseMiddleware<BatchEnrichmentMiddleware>();
```

> **Important:** Use **either** `EnrichmentMiddleware` (standard) **or** `BatchEnrichmentMiddleware` (batch), not both.

---

## BatchResult

Model representing the result of processing a single item within a batch.

**Namespace:** `Sindika.AspNet.Enrichment.Enrichment.Models`

```csharp
public class BatchResult
{
    /// <summary>
    /// Indicates whether the batch processing succeeded.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// The response data for the batch processing result.
    /// </summary>
    public Dictionary<string, object>? Response { get; set; }

    /// <summary>
    /// The error message if the batch processing failed.
    /// </summary>
    public string? Error { get; set; }
}
```

### Properties

| Property   | Type                          | Description                                                |
| ---------- | ----------------------------- | ---------------------------------------------------------- |
| `Success`  | `bool`                        | `true` if enrichment succeeded, `false` otherwise          |
| `Response` | `Dictionary<string, object>?` | The enriched data dictionary on success; `null` on failure |
| `Error`    | `string?`                     | Error message on failure; `null` on success                |

---

## When to Use Batch Enrichment

| Scenario                                                           | Recommended Middleware      |
| ------------------------------------------------------------------ | --------------------------- |
| Standard web API with moderate traffic                             | `EnrichmentMiddleware`      |
| High-throughput API with many concurrent requests                  | `BatchEnrichmentMiddleware` |
| Background processing or microservices with bursty traffic         | `BatchEnrichmentMiddleware` |
| Low-latency requirements (each request needs immediate enrichment) | `EnrichmentMiddleware`      |
