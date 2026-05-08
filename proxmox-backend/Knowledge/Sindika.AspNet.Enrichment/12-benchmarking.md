# Benchmarking

The library includes a built-in benchmarking framework for measuring the performance of enrichment middleware under simulated load conditions.

---

## Components

| Class                        | Namespace                                                | Description                              |
| ---------------------------- | -------------------------------------------------------- | ---------------------------------------- |
| `IMiddlewareBenchmark`       | _(global)_                                               | Interface for benchmark implementations  |
| `MiddlewareBenchmarkRunner`  | `Sindika.AspNet.Enrichment.Benchmark`                    | Generic benchmark runner                 |
| `MiddlewareBenchmarkUtility` | `Sindika.AspNet.Enrichment.Benchmark`                    | Load testing utility                     |
| `BenchmarkResult`            | `Sindika.AspNet.Enrichment.Benchmark`                    | Result model with throughput calculation |
| `EnrichmentBenchmark`        | `Sindika.AspNet.Enrichment.Benchmark.BenchmarkScenarios` | Standard middleware benchmark            |
| `BatchEnrichmentBenchmark`   | `Sindika.AspNet.Enrichment.Benchmark.BenchmarkScenarios` | Batch middleware benchmark               |

---

## IMiddlewareBenchmark

Interface that all benchmark implementations must follow.

```csharp
public interface IMiddlewareBenchmark
{
    /// <summary>
    /// Executes the benchmark and returns the result.
    /// </summary>
    Task<BenchmarkResult> ExecuteAsync();
}
```

---

## BenchmarkResult

Model representing the outcome of a benchmark run.

```csharp
public class BenchmarkResult
{
    public int TotalRequestsHandled { get; set; }
    public int SuccessfulRequests { get; set; }
    public int FailedRequests { get; set; }
    public TimeSpan TotalDuration { get; set; }
    public double Throughput => TotalDuration.TotalSeconds > 0
        ? SuccessfulRequests / TotalDuration.TotalSeconds
        : 0;
    public string MiddlewareName { get; set; } = string.Empty;
}
```

| Property               | Type       | Description                                                     |
| ---------------------- | ---------- | --------------------------------------------------------------- |
| `TotalRequestsHandled` | `int`      | Total number of requests processed during the benchmark         |
| `SuccessfulRequests`   | `int`      | Number of requests that completed without error                 |
| `FailedRequests`       | `int`      | Number of requests that failed                                  |
| `TotalDuration`        | `TimeSpan` | Total wall-clock time of the benchmark                          |
| `Throughput`           | `double`   | Calculated as `SuccessfulRequests / TotalDuration.TotalSeconds` |
| `MiddlewareName`       | `string`   | Name of the middleware being benchmarked                        |

The `ToString()` override provides a formatted summary:

```
Benchmark Results for EnrichmentMiddleware:
    Total Requests: 1000
    Successful Requests: 995
    Failed Requests: 5
    Total Duration: 2.35 seconds
    Throughput: 423.40 requests/second
```

---

## MiddlewareBenchmarkRunner

A generic runner that creates and executes benchmark instances.

```csharp
public class MiddlewareBenchmarkRunner
{
    public async Task<BenchmarkResult> RunBenchmarkAsync<TBenchmark>()
        where TBenchmark : IMiddlewareBenchmark, new();
}
```

**Type constraint:** The benchmark type must implement `IMiddlewareBenchmark` and have a **parameterless constructor**.

**Behavior:**

1. Creates a new instance of `TBenchmark` using the default constructor.
2. Logs the benchmark name to the console.
3. Starts a `Stopwatch` for total duration measurement.
4. Calls `benchmark.ExecuteAsync()`.
5. Sets `TotalDuration` on the result.
6. Returns the `BenchmarkResult`.

**Usage:**

```csharp
var runner = new MiddlewareBenchmarkRunner();
var result = await runner.RunBenchmarkAsync<MyCustomBenchmark>();
Console.WriteLine(result.ToString());
```

---

## MiddlewareBenchmarkUtility

A utility class for running ad-hoc middleware benchmarks with configurable concurrency.

```csharp
public class MiddlewareBenchmarkUtility
{
    public async Task RunBenchmarkAsync(
        Func<HttpContext, Task> middlewareInvocation,
        int totalRequests,
        int concurrentRequests,
        string middlewareName);
}
```

**Parameters:**

- `middlewareInvocation` — The middleware logic to benchmark (receives an `HttpContext`).
- `totalRequests` — Total number of simulated requests. Must be > 0.
- `concurrentRequests` — Maximum concurrent requests (controlled by `SemaphoreSlim`). Must be > 0.
- `middlewareName` — Name for console output labeling.

**Behavior:**

- Creates `DefaultHttpContext` instances for each simulated request.
- Uses a `SemaphoreSlim` to control concurrency.
- Tracks successful and failed requests using `Interlocked.Increment`.
- Outputs benchmark results to the console.

**Usage:**

```csharp
var utility = new MiddlewareBenchmarkUtility();

await utility.RunBenchmarkAsync(
    middlewareInvocation: async context =>
    {
        var manager = context.RequestServices.GetRequiredService<EnrichmentManager>();
        await manager.EnrichAsync(context);
    },
    totalRequests: 10000,
    concurrentRequests: 50,
    middlewareName: "EnrichmentMiddleware"
);
```

---

## EnrichmentBenchmark

Pre-built benchmark scenario for the standard `EnrichmentMiddleware`.

**Namespace:** `Sindika.AspNet.Enrichment.Benchmark.BenchmarkScenarios`

```csharp
public class EnrichmentBenchmark
{
    public EnrichmentBenchmark(IServiceProvider serviceProvider);
    public async Task RunAsync(int totalRequests, int concurrentRequests);
}
```

**Parameters:**

- `serviceProvider` — Resolved `IServiceProvider` with enrichment services registered.
- `totalRequests` — Total requests to simulate. Must be > 0.
- `concurrentRequests` — Concurrent request limit. Must be > 0.

**Usage:**

```csharp
var serviceProvider = builder.Services.BuildServiceProvider();

var benchmark = new EnrichmentBenchmark(serviceProvider);
await benchmark.RunAsync(totalRequests: 5000, concurrentRequests: 20);
```

---

## BatchEnrichmentBenchmark

Pre-built benchmark scenario for the `BatchEnrichmentMiddleware`.

**Namespace:** `Sindika.AspNet.Enrichment.Benchmark.BenchmarkScenarios`

```csharp
public class BatchEnrichmentBenchmark
{
    public BatchEnrichmentBenchmark(IServiceProvider serviceProvider);
    public async Task RunAsync(int totalRequests, int concurrentRequests);
}
```

**Parameters:**

- `serviceProvider` — Resolved `IServiceProvider` with enrichment services and `EnrichmentSettings` registered.
- `totalRequests` — Total requests to simulate. Must be > 0.
- `concurrentRequests` — Concurrent request limit. Must be > 0.

**Behavior:**

- Creates a `BatchEnrichmentMiddleware` instance with a no-op `RequestDelegate`.
- Resolves `ILogger<BatchEnrichmentMiddleware>` and `IOptions<EnrichmentSettings>` from the service provider.
- Each simulated request uses a `DefaultHttpContext` with `RequestServices` set to the service provider.

**Usage:**

```csharp
var serviceProvider = builder.Services.BuildServiceProvider();

var batchBenchmark = new BatchEnrichmentBenchmark(serviceProvider);
await batchBenchmark.RunAsync(totalRequests: 10000, concurrentRequests: 100);
```

---

## Complete Benchmarking Example

```csharp
using Sindika.AspNet.Enrichment;
using Sindika.AspNet.Enrichment.Configuration;
using Sindika.AspNet.Enrichment.Benchmark.BenchmarkScenarios;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<EnrichmentSettings>(
    builder.Configuration.GetSection("EnrichmentSettings")
);
builder.Services.AddEnrichment();

var serviceProvider = builder.Services.BuildServiceProvider();

// Run standard enrichment benchmark
Console.WriteLine("=== Standard Enrichment ===");
var enrichmentBenchmark = new EnrichmentBenchmark(serviceProvider);
await enrichmentBenchmark.RunAsync(totalRequests: 5000, concurrentRequests: 50);

// Run batch enrichment benchmark
Console.WriteLine("\n=== Batch Enrichment ===");
var batchBenchmark = new BatchEnrichmentBenchmark(serviceProvider);
await batchBenchmark.RunAsync(totalRequests: 5000, concurrentRequests: 50);
```
