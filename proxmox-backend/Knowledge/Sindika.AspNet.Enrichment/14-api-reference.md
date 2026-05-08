# API Reference

Complete API reference for all public types in the `Sindika.AspNet.Enrichment` library (v1.1.0).

---

## Namespace: `Sindika.AspNet.Enrichment.Common.Interfaces`

### `IEnricher` (Interface)

The core contract for all enrichers in the pipeline.

| Member                             | Type                               | Description                                                |
| ---------------------------------- | ---------------------------------- | ---------------------------------------------------------- |
| `Name`                             | `string` (get)                     | Unique identifier used in `EnabledEnrichers` configuration |
| `Priority`                         | `int` (get)                        | Execution order priority (lower = earlier)                 |
| `IsCritical`                       | `bool` (get)                       | If `true`, failure halts the pipeline                      |
| `EnrichAsync(HttpContext context)` | `Task<Dictionary<string, object>>` | Executes enrichment logic                                  |

---

## Namespace: `Sindika.AspNet.Enrichment.Common.Extensions`

### `HttpContextExtensions` (Static Class)

| Method               | Signature                                     | Returns  | Description                                                    |
| -------------------- | --------------------------------------------- | -------- | -------------------------------------------------------------- |
| `GetClientIpAddress` | `this HttpContext context`                    | `string` | Gets client IP from `X-Forwarded-For` or `RemoteIpAddress`     |
| `GetHeaderValue`     | `this HttpContext context, string headerName` | `string` | Gets specific header value; returns `""` if not found          |
| `GetUserAgent`       | `this HttpContext context`                    | `string` | Gets `User-Agent` header value; returns `"Unknown"` if missing |

---

## Namespace: `Sindika.AspNet.Enrichment.Common.Utilities`

### `RetryPolicies` (Static Class)

| Method               | Signature                                                                                               | Returns            | Description                                     |
| -------------------- | ------------------------------------------------------------------------------------------------------- | ------------------ | ----------------------------------------------- |
| `DefaultRetryPolicy` | `Action<Exception, TimeSpan, int>? onRetry = null`                                                      | `AsyncRetryPolicy` | 3 retries with exponential backoff (100ms base) |
| `CustomRetryPolicy`  | `int retryCount, Func<int, TimeSpan> backoffStrategy, Action<Exception, TimeSpan, int>? onRetry = null` | `AsyncRetryPolicy` | Custom retry count and backoff strategy         |
| `NoRetryPolicy`      | _(none)_                                                                                                | `AsyncPolicy`      | No-op policy (no retries)                       |

---

## Namespace: `Sindika.AspNet.Enrichment.Configuration`

### `EnrichmentSettings` (Class)

| Property                     | Type                      | Default | Description                                  |
| ---------------------------- | ------------------------- | ------- | -------------------------------------------- |
| `EnabledEnrichers`           | `List<string>`            | `new()` | List of enricher names to execute            |
| `MaxRetries`                 | `int`                     | `3`     | Maximum retry attempts per enricher          |
| `RetryBaseDelayMilliseconds` | `int`                     | `100`   | Base delay for exponential backoff           |
| `EnableDebugLogging`         | `bool`                    | `false` | Enables debug-level logging of enriched data |
| `BatchProcessing`            | `BatchProcessingSettings` | `new()` | Batch processing configuration               |

### `BatchProcessingSettings` (Class)

| Property                    | Type  | Default | Description                                |
| --------------------------- | ----- | ------- | ------------------------------------------ |
| `MaxBatchSize`              | `int` | `10`    | Max requests per batch                     |
| `MaxQueueSize`              | `int` | `100`   | Max queued requests (excess gets HTTP 429) |
| `MaxConcurrentBatches`      | `int` | `3`     | Max simultaneous batches                   |
| `BatchIntervalMilliseconds` | `int` | `10`    | Timer interval for batch triggering        |

---

## Namespace: `Sindika.AspNet.Enrichment`

### `ServiceCollectionExtensions` (Static Class)

| Method          | Signature                          | Returns              | Description                                                     |
| --------------- | ---------------------------------- | -------------------- | --------------------------------------------------------------- |
| `AddEnrichment` | `this IServiceCollection services` | `IServiceCollection` | Registers all enrichment services via Scrutor assembly scanning |

---

## Namespace: `Sindika.AspNet.Enrichment.Enrichment.Enrichers`

All enrichers implement `IEnricher` and accept `ILogger<T>` in their constructors.

### `RequestIdEnricher`

| Property              | Value                           |
| --------------------- | ------------------------------- |
| `Name`                | `"RequestId"`                   |
| `Priority`            | `1`                             |
| `IsCritical`          | `false`                         |
| **Output Key**        | `"RequestId"` → `string` (GUID) |
| **HttpContext.Items** | `"RequestId"`                   |

### `ClientIpEnricher`

| Property              | Value                   |
| --------------------- | ----------------------- |
| `Name`                | `"ClientIp"`            |
| `Priority`            | `1`                     |
| `IsCritical`          | `false`                 |
| **Output Key**        | `"ClientIp"` → `string` |
| **HttpContext.Items** | `"ClientIp"`            |

### `CorrelationIdEnricher`

| Property              | Value                                                                                    |
| --------------------- | ---------------------------------------------------------------------------------------- |
| `Name`                | `"CorrelationId"`                                                                        |
| `Priority`            | `2`                                                                                      |
| `IsCritical`          | `false`                                                                                  |
| **Constructor**       | `ILogger<CorrelationIdEnricher> logger, string correlationIdHeader = "X-Correlation-ID"` |
| **Output Key**        | `"CorrelationId"` → `string` (from header or new GUID)                                   |
| **HttpContext.Items** | `"CorrelationId"`                                                                        |

### `RequestUrlEnricher`

| Property              | Value                                                              |
| --------------------- | ------------------------------------------------------------------ |
| `Name`                | `"RequestUrl"`                                                     |
| `Priority`            | `2`                                                                |
| `IsCritical`          | `false`                                                            |
| **Output Key**        | `"RequestUrl"` → `string` (`{Scheme}://{Host}{Path}{QueryString}`) |
| **HttpContext.Items** | `"RequestUrl"`                                                     |

### `UserAgentEnricher`

| Property              | Value                    |
| --------------------- | ------------------------ |
| `Name`                | `"UserAgent"`            |
| `Priority`            | `2`                      |
| `IsCritical`          | `false`                  |
| **Output Key**        | `"UserAgent"` → `string` |
| **HttpContext.Items** | `"UserAgent"`            |

### `RequestTimeEnricher`

| Property              | Value                                   |
| --------------------- | --------------------------------------- |
| `Name`                | `"RequestTime"`                         |
| `Priority`            | `3`                                     |
| `IsCritical`          | `false`                                 |
| **Output Key**        | `"RequestStartTime"` → `DateTime` (UTC) |
| **HttpContext.Items** | `"RequestStartTime"`                    |

### `ClientInfoEnricher`

| Property              | Value                                                                                               |
| --------------------- | --------------------------------------------------------------------------------------------------- |
| `Name`                | `"ClientInfo"`                                                                                      |
| `Priority`            | `3`                                                                                                 |
| `IsCritical`          | `false`                                                                                             |
| **Output Key**        | `"ClientInfo"` → `Dictionary<string, object>` (`OperatingSystem`, `Browser`, `Device`, `UserAgent`) |
| **HttpContext.Items** | `"ClientInfo"`                                                                                      |

### `HttpHeaderEnricher`

| Property              | Value                                                                        |
| --------------------- | ---------------------------------------------------------------------------- |
| `Name`                | `"HttpHeader"`                                                               |
| `Priority`            | `4`                                                                          |
| `IsCritical`          | `false`                                                                      |
| **Constructor**       | `ILogger<HttpHeaderEnricher> logger, IEnumerable<string>? headerKeys = null` |
| **Output Key**        | `"HttpHeaders"` → `Dictionary<string, string>`                               |
| **HttpContext.Items** | `"HttpHeaders"`                                                              |

### `QueryParameterEnricher`

| Property              | Value                                          |
| --------------------- | ---------------------------------------------- |
| `Name`                | `"QueryParameter"`                             |
| `Priority`            | `4`                                            |
| `IsCritical`          | `false`                                        |
| **Output Key**        | `"QueryParams"` → `Dictionary<string, string>` |
| **HttpContext.Items** | `"QueryParams"`                                |

### `UserInformationEnricher`

| Property              | Value                                                                                 |
| --------------------- | ------------------------------------------------------------------------------------- |
| `Name`                | `"UserInformation"`                                                                   |
| `Priority`            | `5`                                                                                   |
| `IsCritical`          | `false`                                                                               |
| **Output Key**        | `"UserInfo"` → `Dictionary<string, object>` (`IsAuthenticated`, `UserName`, `Claims`) |
| **HttpContext.Items** | _(none)_                                                                              |

### `MachineInformationEnricher`

| Property              | Value                                                                                                                                                       |
| --------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Name`                | `"MachineInformation"`                                                                                                                                      |
| `Priority`            | `6`                                                                                                                                                         |
| `IsCritical`          | `false`                                                                                                                                                     |
| **Output Key**        | `"MachineInfo"` → `Dictionary<string, object>` (`MachineName`, `OSVersion`, `ProcessorCount`, `Is64BitProcess`, `DotNetVersion`, `ThreadId`, `TotalMemory`) |
| **HttpContext.Items** | `"MachineInfo"`                                                                                                                                             |
| **Caching**           | Static machine info is lazily cached via `Lazy<T>`                                                                                                          |

---

## Namespace: `Sindika.AspNet.Enrichment.Enrichment.Managers`

### `EnrichmentManager` (Class, Scoped)

| Member        | Signature                                                                                                    | Description                                      |
| ------------- | ------------------------------------------------------------------------------------------------------------ | ------------------------------------------------ |
| Constructor   | `IEnumerable<IEnricher> enrichers, IOptions<EnrichmentSettings> settings, ILogger<EnrichmentManager> logger` | Initializes with enrichers, settings, and logger |
| `EnrichAsync` | `HttpContext context` → `Task<Dictionary<string, object>>`                                                   | Executes the enrichment pipeline                 |

### `BatchEnrichmentManager` (Class)

| Member             | Signature                                                                                         | Description                            |
| ------------------ | ------------------------------------------------------------------------------------------------- | -------------------------------------- |
| Constructor        | `IEnumerable<IEnricher> enrichers`                                                                | Initializes with enrichers             |
| `EnrichBatchAsync` | `IEnumerable<HttpContext> contexts` → `Task<Dictionary<HttpContext, Dictionary<string, object>>>` | Enriches multiple contexts in parallel |

---

## Namespace: `Sindika.AspNet.Enrichment.Enrichment.Middleware`

### `EnrichmentMiddleware` (Class)

| Member        | Signature                                                    | Description                                                            |
| ------------- | ------------------------------------------------------------ | ---------------------------------------------------------------------- |
| Constructor   | `RequestDelegate next, ILogger<EnrichmentMiddleware> logger` | Standard middleware constructor                                        |
| `InvokeAsync` | `HttpContext context` → `Task`                               | Processes enrichment and stores in `HttpContext.Items["EnrichedData"]` |

### `BatchEnrichmentMiddleware` (Class)

| Member        | Signature                                                                                                | Description                           |
| ------------- | -------------------------------------------------------------------------------------------------------- | ------------------------------------- |
| Constructor   | `RequestDelegate next, ILogger<BatchEnrichmentMiddleware> logger, IOptions<EnrichmentSettings> settings` | Batch middleware constructor          |
| `InvokeAsync` | `HttpContext context` → `Task`                                                                           | Queues and batch-processes enrichment |

---

## Namespace: `Sindika.AspNet.Enrichment.Enrichment.Models`

### `BatchResult` (Class)

| Property   | Type                          | Description                             |
| ---------- | ----------------------------- | --------------------------------------- |
| `Success`  | `bool`                        | Whether batch item processing succeeded |
| `Response` | `Dictionary<string, object>?` | Enriched data on success                |
| `Error`    | `string?`                     | Error message on failure                |

---

## Namespace: `Sindika.AspNet.Enrichment.Enrichment.Validators`

### `EnricherOutputValidator` (Static Class)

| Method                  | Signature                                                                               | Returns        | Description                |
| ----------------------- | --------------------------------------------------------------------------------------- | -------------- | -------------------------- |
| `ValidateRequiredKeys`  | `Dictionary<string, object> output, IEnumerable<string> requiredKeys`                   | `List<string>` | Missing key names          |
| `ValidateNonNullValues` | `Dictionary<string, object> output`                                                     | `List<string>` | Keys with null values      |
| `ValidateWithPredicate` | `Dictionary<string, object> output, Func<KeyValuePair<string, object>, bool> predicate` | `List<string>` | Keys failing the predicate |

---

## Namespace: `Sindika.AspNet.Enrichment.Metrics`

### `EnrichmentMetrics` (Static Class)

| Method                  | Signature                                        | Description                          |
| ----------------------- | ------------------------------------------------ | ------------------------------------ |
| `StartExecutionTimer`   | `string enricherName`                            | Starts a `Stopwatch` for an enricher |
| `StopExecutionTimer`    | `string enricherName, ILogger logger`            | Stops timer and logs elapsed time    |
| `IncrementSuccessCount` | `string enricherName`                            | Increments success counter           |
| `IncrementErrorCount`   | `string enricherName`                            | Increments error counter             |
| `GetMetricsSummary`     | _(none)_ → `Dictionary<string, EnricherMetrics>` | Returns all metrics                  |
| `ResetMetrics`          | _(none)_                                         | Clears all metrics                   |

### `EnricherMetrics` (Class)

| Property       | Type  | Description                     |
| -------------- | ----- | ------------------------------- |
| `SuccessCount` | `int` | Number of successful executions |
| `ErrorCount`   | `int` | Number of errors                |

---

## Namespace: `Sindika.AspNet.Enrichment.Benchmark`

### `IMiddlewareBenchmark` (Interface)

| Method         | Signature                          | Description        |
| -------------- | ---------------------------------- | ------------------ |
| `ExecuteAsync` | _(none)_ → `Task<BenchmarkResult>` | Runs the benchmark |

### `BenchmarkResult` (Class)

| Property               | Type                | Description                        |
| ---------------------- | ------------------- | ---------------------------------- |
| `TotalRequestsHandled` | `int`               | Total requests processed           |
| `SuccessfulRequests`   | `int`               | Successful requests                |
| `FailedRequests`       | `int`               | Failed requests                    |
| `TotalDuration`        | `TimeSpan`          | Total benchmark duration           |
| `Throughput`           | `double` (computed) | Requests per second                |
| `MiddlewareName`       | `string`            | Name of the benchmarked middleware |

### `MiddlewareBenchmarkRunner` (Class)

| Method                          | Signature                          | Description                                                                                |
| ------------------------------- | ---------------------------------- | ------------------------------------------------------------------------------------------ |
| `RunBenchmarkAsync<TBenchmark>` | _(none)_ → `Task<BenchmarkResult>` | Runs a benchmark of type `TBenchmark` (must implement `IMiddlewareBenchmark` with `new()`) |

### `MiddlewareBenchmarkUtility` (Class)

| Method              | Signature                                                                                                        | Description                          |
| ------------------- | ---------------------------------------------------------------------------------------------------------------- | ------------------------------------ |
| `RunBenchmarkAsync` | `Func<HttpContext, Task> middlewareInvocation, int totalRequests, int concurrentRequests, string middlewareName` | Runs an ad-hoc performance benchmark |

---

## Namespace: `Sindika.AspNet.Enrichment.Benchmark.BenchmarkScenarios`

### `EnrichmentBenchmark` (Class)

| Member      | Signature                                            | Description                          |
| ----------- | ---------------------------------------------------- | ------------------------------------ |
| Constructor | `IServiceProvider serviceProvider`                   | Initializes with DI service provider |
| `RunAsync`  | `int totalRequests, int concurrentRequests` → `Task` | Benchmarks `EnrichmentMiddleware`    |

### `BatchEnrichmentBenchmark` (Class)

| Member      | Signature                                            | Description                            |
| ----------- | ---------------------------------------------------- | -------------------------------------- |
| Constructor | `IServiceProvider serviceProvider`                   | Initializes with DI service provider   |
| `RunAsync`  | `int totalRequests, int concurrentRequests` → `Task` | Benchmarks `BatchEnrichmentMiddleware` |
