# IEnricher Interface

The `IEnricher` interface is the core contract for all enrichers in the Sindika.AspNet.Enrichment library. Every built-in and custom enricher must implement this interface.

---

## Definition

**Namespace:** `Sindika.AspNet.Enrichment.Common.Interfaces`

```csharp
public interface IEnricher
{
    /// <summary>
    /// Gets the name of the enricher, used for identification in configuration and logs.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the priority of the enricher. Enrichers with lower priority values are executed first.
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// Indicates whether the enricher is critical.
    /// If true, a failure in this enricher should halt the enrichment process.
    /// </summary>
    bool IsCritical { get; }

    /// <summary>
    /// Executes the enrichment logic and returns the enriched data.
    /// </summary>
    /// <param name="context">The HTTP context of the current request.</param>
    /// <returns>A dictionary containing the enriched data as key-value pairs.</returns>
    Task<Dictionary<string, object>> EnrichAsync(HttpContext context);
}
```

---

## Properties

### `Name` (string)

- **Purpose:** Unique identifier for the enricher in the pipeline.
- **Used by:**
  - `EnrichmentSettings.EnabledEnrichers` — only enrichers whose `Name` appears in this list are executed.
  - Logging — enricher name is logged during execution, retry, and failure events.
  - `EnrichmentMetrics` — metrics are tracked per enricher name.
- **Convention:** Use PascalCase names without spaces (e.g., `"RequestId"`, `"ClientInfo"`, `"MachineInformation"`).

### `Priority` (int)

- **Purpose:** Determines the order in which enrichers are sorted before execution.
- **Behavior:** Enrichers with **lower** `Priority` values come first in the sorted list.
- **Note:** Although enrichers are sorted by priority, the `EnrichmentManager` executes them **concurrently** via `Task.WhenAll`. Priority primarily affects ordering in the enricher list but does not guarantee sequential execution.
- **Built-in priority assignments:**

| Priority | Enrichers                                                          |
| -------- | ------------------------------------------------------------------ |
| 1        | `RequestIdEnricher`, `ClientIpEnricher`                            |
| 2        | `CorrelationIdEnricher`, `RequestUrlEnricher`, `UserAgentEnricher` |
| 3        | `RequestTimeEnricher`, `ClientInfoEnricher`                        |
| 4        | `HttpHeaderEnricher`, `QueryParameterEnricher`                     |
| 5        | `UserInformationEnricher`                                          |
| 6        | `MachineInformationEnricher`                                       |

### `IsCritical` (bool)

- **Purpose:** Marks the enricher as critical for the pipeline.
- **Behavior:**
  - If `IsCritical = true` and the enricher fails (after all retries), the `EnrichmentManager` collects the exception and throws an `AggregateException` with the message `"One or more critical enrichers failed."`.
  - If `IsCritical = false` and the enricher fails, a warning is logged but the pipeline continues processing other enrichers.
- **Default for built-in enrichers:** All built-in enrichers have `IsCritical => false`.

---

## Method

### `EnrichAsync(HttpContext context)`

- **Parameters:**
  - `context` — The `HttpContext` of the current HTTP request.
- **Returns:** `Task<Dictionary<string, object>>` — A dictionary containing key-value pairs of enriched data.
- **Behavior:**
  - The method should extract or generate contextual data from the `HttpContext`.
  - The returned dictionary keys become keys in the merged enriched data stored in `HttpContext.Items["EnrichedData"]`.
  - The method may also store data directly in `HttpContext.Items` for individual access (e.g., `context.Items["RequestId"] = requestId`).
  - If `context` is `null`, throw `ArgumentNullException`.

---

## How the Pipeline Uses IEnricher

```mermaid
sequenceDiagram
    participant M as EnrichmentManager
    participant S as EnrichmentSettings
    participant E as IEnricher[]

    M->>S: Read EnabledEnrichers list
    M->>E: Filter enrichers where Name is in EnabledEnrichers
    M->>E: Sort filtered enrichers by Priority (ascending)
    M->>E: Execute all enrichers concurrently (Task.WhenAll)
    E-->>M: Return Dictionary<string, object> from each enricher
    M->>M: Merge all dictionaries into ConcurrentDictionary
    M->>M: Check for critical enricher failures
    M-->>M: Return final merged Dictionary<string, object>
```

---

## Implementing IEnricher

### Minimal Example

```csharp
using Microsoft.AspNetCore.Http;
using Sindika.AspNet.Enrichment.Common.Interfaces;

public class CustomEnricher : IEnricher
{
    public string Name => "CustomEnricher";
    public int Priority => 10;
    public bool IsCritical => false;

    public async Task<Dictionary<string, object>> EnrichAsync(HttpContext context)
    {
        return await Task.FromResult(new Dictionary<string, object>
        {
            { "CustomData", "YourValue" }
        });
    }
}
```

### With Logger and Error Handling

```csharp
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Sindika.AspNet.Enrichment.Common.Interfaces;

public class AdvancedCustomEnricher : IEnricher
{
    private readonly ILogger<AdvancedCustomEnricher> _logger;

    public AdvancedCustomEnricher(ILogger<AdvancedCustomEnricher> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public string Name => "AdvancedCustom";
    public int Priority => 7;
    public bool IsCritical => true; // Pipeline halts if this fails

    public async Task<Dictionary<string, object>> EnrichAsync(HttpContext context)
    {
        if (context == null)
            throw new ArgumentNullException(nameof(context));

        _logger.LogInformation("Running advanced custom enricher.");

        var tenantId = context.Request.Headers["X-Tenant-ID"].ToString();

        var result = new Dictionary<string, object>
        {
            { "TenantId", string.IsNullOrEmpty(tenantId) ? "Unknown" : tenantId }
        };

        context.Items["TenantId"] = result["TenantId"];

        return await Task.FromResult(result);
    }
}
```

See [Custom Enrichers](09-custom-enrichers.md) for a complete guide on creating and registering custom enrichers.
