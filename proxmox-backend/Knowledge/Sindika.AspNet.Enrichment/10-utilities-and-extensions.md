# Utilities and Extensions

The library includes utility classes and extension methods that support the enrichment pipeline. These can also be used independently in your application code.

---

## HttpContextExtensions

**Namespace:** `Sindika.AspNet.Enrichment.Common.Extensions`

Static extension methods for `HttpContext` that simplify common HTTP data extraction tasks.

### `GetClientIpAddress()`

Retrieves the client's IP address, supporting proxy environments.

```csharp
public static string GetClientIpAddress(this HttpContext context)
```

**Parameters:**

- `context` — The HTTP context. Throws `ArgumentNullException` if `null`.

**Returns:** The client's IP address as a string, or `"Unknown"` if not determinable.

**Behavior:**

1. Checks the `X-Forwarded-For` header (commonly set by reverse proxies and load balancers).
2. If the header is present, returns the **first** IP address in the comma-separated list (trimmed).
3. If the header is missing or invalid, falls back to `HttpContext.Connection.RemoteIpAddress`.
4. Returns `"Unknown"` if neither source provides an IP.

**Usage:**

```csharp
using Sindika.AspNet.Enrichment.Common.Extensions;

var clientIp = context.GetClientIpAddress();
// Returns: "192.168.1.100" or "::1" for localhost
```

---

### `GetHeaderValue()`

Retrieves the value of a specific HTTP header.

```csharp
public static string GetHeaderValue(this HttpContext context, string headerName)
```

**Parameters:**

- `context` — The HTTP context. Throws `ArgumentNullException` if `null`.
- `headerName` — The header name to retrieve. Throws `ArgumentException` if null, empty, or whitespace.

**Returns:** The header value as a string, or `string.Empty` if the header is not present.

**Usage:**

```csharp
using Sindika.AspNet.Enrichment.Common.Extensions;

var token = context.GetHeaderValue("x-token");
var contentType = context.GetHeaderValue("Content-Type");
```

---

### `GetUserAgent()`

Retrieves the `User-Agent` header value.

```csharp
public static string GetUserAgent(this HttpContext context)
```

**Parameters:**

- `context` — The HTTP context. Throws `ArgumentNullException` if `null`.

**Returns:** The User-Agent string, or `"Unknown"` if the header is missing or empty.

**Usage:**

```csharp
using Sindika.AspNet.Enrichment.Common.Extensions;

var userAgent = context.GetUserAgent();
// Returns: "Mozilla/5.0 (Windows NT 10.0; Win64; x64) ..."
```

---

## RetryPolicies

**Namespace:** `Sindika.AspNet.Enrichment.Common.Utilities`

Static factory class for creating Polly-based retry policies used internally by the enrichment pipeline.

### `DefaultRetryPolicy()`

Creates a retry policy that retries 3 times with exponential backoff (100ms base delay).

```csharp
public static AsyncRetryPolicy DefaultRetryPolicy(
    Action<Exception, TimeSpan, int>? onRetry = null)
```

**Parameters:**

- `onRetry` — Optional callback invoked on each retry attempt. Receives the exception, delay timespan, and retry count.

**Retry Schedule:**
| Attempt | Delay |
|---|---|
| 1st | 200ms (`100 * 2^1`) |
| 2nd | 400ms (`100 * 2^2`) |
| 3rd | 800ms (`100 * 2^3`) |

**Usage:**

```csharp
using Sindika.AspNet.Enrichment.Common.Utilities;

var policy = RetryPolicies.DefaultRetryPolicy((ex, delay, count) =>
{
    Console.WriteLine($"Retry {count} after {delay.TotalMilliseconds}ms: {ex.Message}");
});

await policy.ExecuteAsync(async () =>
{
    // Your code that may fail transiently
    await SomeUnreliableOperation();
});
```

---

### `CustomRetryPolicy()`

Creates a retry policy with custom retry count and backoff strategy.

```csharp
public static AsyncRetryPolicy CustomRetryPolicy(
    int retryCount,
    Func<int, TimeSpan> backoffStrategy,
    Action<Exception, TimeSpan, int>? onRetry = null)
```

**Parameters:**

- `retryCount` — Number of retry attempts. Must be > 0; otherwise throws `ArgumentException`.
- `backoffStrategy` — Function that calculates delay based on the retry attempt number.
- `onRetry` — Optional callback invoked on each retry attempt.

**Usage:**

```csharp
// Linear backoff: 500ms, 1000ms, 1500ms
var policy = RetryPolicies.CustomRetryPolicy(
    retryCount: 3,
    backoffStrategy: attempt => TimeSpan.FromMilliseconds(500 * attempt),
    onRetry: (ex, delay, count) => logger.LogWarning($"Retry {count}: {ex.Message}")
);

// Constant delay: 200ms between each retry
var constantPolicy = RetryPolicies.CustomRetryPolicy(
    retryCount: 5,
    backoffStrategy: _ => TimeSpan.FromMilliseconds(200)
);
```

---

### `NoRetryPolicy()`

Creates a no-op policy that does not retry. Useful for testing or disabling retries.

```csharp
public static AsyncPolicy NoRetryPolicy()
```

**Returns:** A no-op `AsyncPolicy` (Polly `Policy.NoOpAsync()`).

**Usage:**

```csharp
var policy = RetryPolicies.NoRetryPolicy();

// Executes once without any retry logic
await policy.ExecuteAsync(async () =>
{
    await SomeOperation();
});
```

---

## EnricherOutputValidator

**Namespace:** `Sindika.AspNet.Enrichment.Enrichment.Validators`

Static utility class for validating the output of enrichers. Useful in tests and pipeline validation.

### `ValidateRequiredKeys()`

Validates that the enricher output contains all required keys.

```csharp
public static List<string> ValidateRequiredKeys(
    Dictionary<string, object> output,
    IEnumerable<string> requiredKeys)
```

**Parameters:**

- `output` — The enricher output dictionary. Throws `ArgumentNullException` if `null`.
- `requiredKeys` — List of required keys. Throws `ArgumentNullException` if `null`.

**Returns:** A list of missing keys. Empty if all required keys are present.

**Usage:**

```csharp
using Sindika.AspNet.Enrichment.Enrichment.Validators;

var output = new Dictionary<string, object>
{
    { "RequestId", "abc-123" },
    { "ClientIp", "192.168.1.1" }
};

var missing = EnricherOutputValidator.ValidateRequiredKeys(
    output,
    new[] { "RequestId", "ClientIp", "CorrelationId" }
);
// missing = ["CorrelationId"]
```

---

### `ValidateNonNullValues()`

Validates that all values in the enricher output are non-null.

```csharp
public static List<string> ValidateNonNullValues(Dictionary<string, object> output)
```

**Parameters:**

- `output` — The enricher output dictionary. Throws `ArgumentNullException` if `null`.

**Returns:** A list of keys with `null` values. Empty if all values are non-null.

**Usage:**

```csharp
var output = new Dictionary<string, object>
{
    { "RequestId", "abc-123" },
    { "ClientIp", null! }
};

var nullKeys = EnricherOutputValidator.ValidateNonNullValues(output);
// nullKeys = ["ClientIp"]
```

---

### `ValidateWithPredicate()`

Validates the enricher output against a custom predicate for each key-value pair.

```csharp
public static List<string> ValidateWithPredicate(
    Dictionary<string, object> output,
    Func<KeyValuePair<string, object>, bool> predicate)
```

**Parameters:**

- `output` — The enricher output dictionary. Throws `ArgumentNullException` if `null`.
- `predicate` — A function that returns `true` if the key-value pair is valid. Throws `ArgumentNullException` if `null`.

**Returns:** A list of keys that **fail** the predicate. Empty if all pass.

**Usage:**

```csharp
var output = new Dictionary<string, object>
{
    { "RequestId", "abc-123" },
    { "ClientIp", "" },
    { "CorrelationId", "def-456" }
};

// Find keys with empty-string values
var invalidKeys = EnricherOutputValidator.ValidateWithPredicate(
    output,
    kvp => kvp.Value is string s && !string.IsNullOrEmpty(s)
);
// invalidKeys = ["ClientIp"]
```

---

## ServiceCollectionExtensions

**Namespace:** `Sindika.AspNet.Enrichment`

Extension method for registering all enrichment services in the DI container.

### `AddEnrichment()`

```csharp
public static IServiceCollection AddEnrichment(this IServiceCollection services)
```

**Returns:** The updated `IServiceCollection` for method chaining.

**Registrations performed:**

1. `Func<IEnumerable<IEnricher>>` — Factory delegate for dynamically resolving all `IEnricher` instances (Singleton).
2. `EnrichmentManager` — The enrichment pipeline orchestrator (Scoped).
3. All classes implementing `IEnricher` — Auto-discovered via **Scrutor** assembly scanning from the assembly containing `IEnricher` (Singleton).

**Usage:**

```csharp
builder.Services.AddEnrichment();
```

> **Note:** This method scans only the assembly containing `IEnricher` (i.e., `Sindika.AspNet.Enrichment`). Custom enrichers in other assemblies must be registered manually. See [Custom Enrichers](09-custom-enrichers.md).
