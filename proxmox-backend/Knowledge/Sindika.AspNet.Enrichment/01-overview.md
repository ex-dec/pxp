# Sindika.AspNet.Enrichment — Overview

## Introduction

**Sindika.AspNet.Enrichment** is an internal .NET library (NuGet package) developed by PT Sinergi Dimensi Informatika. It provides a middleware-based solution for enriching HTTP requests with custom contextual data in ASP.NET Core applications.

- **Package ID:** `Sindika.AspNet.Enrichment`
- **Current Version:** `1.1.0`
- **Target Framework:** `.NET 9.0`
- **License:** MIT

The library automatically attaches metadata — such as request IDs, correlation IDs, client information, machine details, and more — to every incoming HTTP request. This enriched data is made available to downstream middleware and endpoint handlers via `HttpContext.Items["EnrichedData"]`.

---

## Key Features

| Feature                         | Description                                                                                                                                                                             |
| ------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Pluggable Enricher Pipeline** | Define which enrichers run via configuration. Add custom enrichers by implementing `IEnricher`.                                                                                         |
| **11 Built-in Enrichers**       | Request ID, Correlation ID, Request URL, Client IP, Request Time, Client Info (UA parsing), User Information (claims), Machine Information, HTTP Headers, Query Parameters, User Agent. |
| **Automatic DI Registration**   | `AddEnrichment()` auto-discovers all `IEnricher` implementations via Scrutor assembly scanning.                                                                                         |
| **Retry Policies**              | Built-in Polly-based exponential backoff retry for transient enricher failures.                                                                                                         |
| **Critical Enricher Support**   | Mark enrichers as critical — if they fail, the entire pipeline halts with an `AggregateException`.                                                                                      |
| **Batch Processing**            | `BatchEnrichmentMiddleware` queues and processes multiple requests in configurable batches with concurrency control.                                                                    |
| **Observability & Metrics**     | `EnrichmentMetrics` static class tracks execution time, success counts, and error counts per enricher.                                                                                  |
| **Benchmarking Framework**      | Built-in benchmarking utilities to measure middleware throughput and latency.                                                                                                           |
| **Output Validation**           | `EnricherOutputValidator` validates enricher output for required keys, non-null values, and custom predicates.                                                                          |

---

## Architecture

```mermaid
graph TD
    A["HTTP Request"] --> B["EnrichmentMiddleware"]
    B --> C["EnrichmentManager"]
    C --> D["Filter Enabled Enrichers"]
    D --> E["Order by Priority"]
    E --> F["Execute Enrichers Concurrently via Task.WhenAll"]
    F --> G["RequestIdEnricher"]
    F --> H["CorrelationIdEnricher"]
    F --> I["ClientIpEnricher"]
    F --> J["... Other Enrichers"]
    G --> K["Merge Results into ConcurrentDictionary"]
    H --> K
    I --> K
    J --> K
    K --> L["Store in HttpContext.Items EnrichedData"]
    L --> M["Next Middleware / Endpoint"]
```

### Pipeline Flow

1. **HTTP Request** arrives at the ASP.NET Core pipeline.
2. **`EnrichmentMiddleware`** intercepts the request and resolves `EnrichmentManager` from DI.
3. **`EnrichmentManager.EnrichAsync()`** filters enrichers by `EnabledEnrichers` configuration, orders them by `Priority`, and executes them **concurrently** using `Task.WhenAll`.
4. Each enricher runs with a **Polly retry policy** (configurable retries with exponential backoff).
5. If a **critical enricher** fails after retries, an `AggregateException` is thrown, halting the pipeline.
6. If a **non-critical enricher** fails, the error is logged and the pipeline continues.
7. All enricher outputs are **merged** into a single `Dictionary<string, object>`.
8. The merged data is stored in **`HttpContext.Items["EnrichedData"]`** for downstream access.
9. The request continues to the **next middleware or endpoint**.

### Batch Processing Flow (Alternative)

For high-throughput scenarios, the `BatchEnrichmentMiddleware` provides an alternative flow:

1. Incoming requests are **queued** into a `ConcurrentQueue`.
2. A **timer** or **queue-size threshold** triggers batch processing.
3. Batches are processed **concurrently** (controlled by `MaxConcurrentBatches` semaphore).
4. If the queue exceeds `MaxQueueSize`, new requests receive HTTP **429 Too Many Requests**.

---

## Project Structure

```
sindika.aspnet.enrichment/
├── src/
│   ├── Benchmark/                          # Performance benchmarking framework
│   │   ├── BenchmarkResult.cs              # Benchmark result model
│   │   ├── IMiddlewareBenchmark.cs         # Benchmark interface
│   │   ├── MiddlewareBenchmarkRunner.cs    # Generic benchmark runner
│   │   ├── MiddlewareBenchmarkUtility.cs   # Utility for simulated load testing
│   │   └── BenchmarkScenarios/
│   │       ├── EnrichmentBenchmark.cs      # Standard middleware benchmark
│   │       └── BatchEnrichmentBenchmark.cs # Batch middleware benchmark
│   │
│   ├── Common/                             # Shared contracts and utilities
│   │   ├── Extensions/
│   │   │   └── HttpContextExtensions.cs    # GetClientIpAddress, GetHeaderValue, GetUserAgent
│   │   ├── Interfaces/
│   │   │   └── IEnricher.cs                # Core enricher interface
│   │   └── Utilities/
│   │       └── RetryPolicies.cs            # Polly-based retry policy factory
│   │
│   ├── Configuration/
│   │   └── EnrichmentSettings.cs           # EnrichmentSettings + BatchProcessingSettings
│   │
│   ├── Enrichment/                         # Core enrichment engine
│   │   ├── Enrichers/                      # 11 built-in enricher implementations
│   │   │   ├── ClientInfoEnricher.cs
│   │   │   ├── ClientIpEnricher.cs
│   │   │   ├── CorrelationIdEnricher.cs
│   │   │   ├── HttpHeaderEnricher.cs
│   │   │   ├── MachineInformationEnricher.cs
│   │   │   ├── QueryParameterEnricher.cs
│   │   │   ├── RequestIdEnricher.cs
│   │   │   ├── RequestTimeEnricher.cs
│   │   │   ├── RequestUrlEnricher.cs
│   │   │   ├── UserAgentEnricher.cs
│   │   │   └── UserInformationEnricher.cs
│   │   ├── Extensions/
│   │   │   └── ServiceCollectionExtensions.cs  # AddEnrichment() DI registration
│   │   ├── Managers/
│   │   │   ├── EnrichmentManager.cs        # Single-request enrichment orchestrator
│   │   │   └── BatchEnrichmentManager.cs   # Multi-request batch enrichment
│   │   ├── Middleware/
│   │   │   ├── EnrichmentMiddleware.cs      # Standard enrichment middleware
│   │   │   └── BatchEnrichmentMiddleware.cs # Batch enrichment middleware
│   │   ├── Models/
│   │   │   └── BatchResult.cs              # Batch processing result model
│   │   └── Validators/
│   │       └── EnricherOutputValidator.cs  # Output validation utilities
│   │
│   └── Observability/
│       └── Metrics/
│           └── EnrichmentMetrics.cs        # Per-enricher metrics tracking
│
├── Sindika.AspNet.Enrichment.csproj
├── Sindika.AspNet.Enrichment.sln
└── README.md
```

---

## Dependencies

| Package                                  | Version | Purpose                                                   |
| ---------------------------------------- | ------- | --------------------------------------------------------- |
| `Microsoft.AspNetCore.Http`              | 2.2.2   | `HttpContext` abstractions                                |
| `Microsoft.AspNetCore.Http.Abstractions` | 2.2.0   | HTTP abstractions                                         |
| `Microsoft.Extensions.Logging`           | 9.0.0   | Logging infrastructure                                    |
| `Microsoft.Extensions.Logging.Console`   | 9.0.0   | Console logging provider                                  |
| `Polly`                                  | 8.5.0   | Retry policies with exponential backoff                   |
| `Scrutor`                                | 5.1.0   | Assembly scanning for automatic DI registration           |
| `System.Text.Encodings.Web`              | 9.0.0   | Text encoding utilities                                   |
| `UAParser`                               | 3.1.47  | User-Agent string parsing (browser, OS, device detection) |

---

## Namespaces

| Namespace                                                | Contents                                            |
| -------------------------------------------------------- | --------------------------------------------------- |
| `Sindika.AspNet.Enrichment.Common.Interfaces`            | `IEnricher` interface                               |
| `Sindika.AspNet.Enrichment.Common.Extensions`            | `HttpContextExtensions`                             |
| `Sindika.AspNet.Enrichment.Common.Utilities`             | `RetryPolicies`                                     |
| `Sindika.AspNet.Enrichment.Configuration`                | `EnrichmentSettings`, `BatchProcessingSettings`     |
| `Sindika.AspNet.Enrichment.Enrichment.Enrichers`         | All 11 built-in enricher classes                    |
| `Sindika.AspNet.Enrichment.Enrichment.Managers`          | `EnrichmentManager`, `BatchEnrichmentManager`       |
| `Sindika.AspNet.Enrichment.Enrichment.Middleware`        | `EnrichmentMiddleware`, `BatchEnrichmentMiddleware` |
| `Sindika.AspNet.Enrichment.Enrichment.Models`            | `BatchResult`                                       |
| `Sindika.AspNet.Enrichment.Enrichment.Validators`        | `EnricherOutputValidator`                           |
| `Sindika.AspNet.Enrichment`                              | `ServiceCollectionExtensions` (`AddEnrichment()`)   |
| `Sindika.AspNet.Enrichment.Metrics`                      | `EnrichmentMetrics`, `EnricherMetrics`              |
| `Sindika.AspNet.Enrichment.Benchmark`                    | Benchmark classes                                   |
| `Sindika.AspNet.Enrichment.Benchmark.BenchmarkScenarios` | `EnrichmentBenchmark`, `BatchEnrichmentBenchmark`   |
