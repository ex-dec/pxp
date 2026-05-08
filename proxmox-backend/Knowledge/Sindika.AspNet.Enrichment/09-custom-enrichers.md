# Custom Enrichers

This guide explains how to create, register, and use custom enrichers to extend the enrichment pipeline with your own application-specific data.

---

## Creating a Custom Enricher

Every custom enricher must implement the `IEnricher` interface from the `Sindika.AspNet.Enrichment.Common.Interfaces` namespace.

### Step 1: Implement `IEnricher`

```csharp
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Sindika.AspNet.Enrichment.Common.Interfaces;

namespace MyApp.Enrichers
{
    /// <summary>
    /// Custom enricher that extracts the tenant ID from request headers.
    /// </summary>
    public class TenantIdEnricher : IEnricher
    {
        private readonly ILogger<TenantIdEnricher> _logger;

        public TenantIdEnricher(ILogger<TenantIdEnricher> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// The name used in EnabledEnrichers configuration.
        /// </summary>
        public string Name => "TenantId";

        /// <summary>
        /// Priority determines execution order (lower = earlier).
        /// </summary>
        public int Priority => 1;

        /// <summary>
        /// If true, pipeline halts on failure. Set to true for business-critical data.
        /// </summary>
        public bool IsCritical => true;

        public async Task<Dictionary<string, object>> EnrichAsync(HttpContext context)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            _logger.LogInformation("Extracting tenant ID from request.");

            var tenantId = context.Request.Headers["X-Tenant-ID"].ToString();

            if (string.IsNullOrWhiteSpace(tenantId))
            {
                _logger.LogWarning("X-Tenant-ID header is missing. Using default.");
                tenantId = "default";
            }

            // Store individually in HttpContext.Items for direct access
            context.Items["TenantId"] = tenantId;

            return await Task.FromResult(new Dictionary<string, object>
            {
                { "TenantId", tenantId }
            });
        }
    }
}
```

### Step 2: Add the Enricher Name to Configuration

Add your custom enricher's `Name` to the `EnabledEnrichers` list in `appsettings.json`:

```json
{
  "EnrichmentSettings": {
    "EnabledEnrichers": ["RequestId", "CorrelationId", "TenantId"]
  }
}
```

> **Important:** If the custom enricher's `Name` is not in `EnabledEnrichers`, it will be registered but **never executed**.

---

## Registration Methods

### Method 1: Automatic Registration (Recommended)

If your custom enricher is in the **same assembly** as `IEnricher`, the `AddEnrichment()` method will discover and register it automatically via Scrutor assembly scanning:

```csharp
// In Program.cs — no additional registration needed
builder.Services.AddEnrichment();
```

`AddEnrichment()` scans the assembly containing `IEnricher` for all implementations and registers them as singletons.

### Method 2: Automatic Registration (Different Assembly)

If your custom enricher is in a **different assembly**, you need to register it manually alongside `AddEnrichment()`:

```csharp
// Register auto-discovered enrichers from the library assembly
builder.Services.AddEnrichment();

// Register custom enricher from your application assembly
builder.Services.AddSingleton<IEnricher, TenantIdEnricher>();
```

### Method 3: Manual Registration (Full Control)

Register each enricher explicitly without using `AddEnrichment()`:

```csharp
// Register specific enrichers manually
builder.Services.AddSingleton<IEnricher, RequestIdEnricher>();
builder.Services.AddSingleton<IEnricher, CorrelationIdEnricher>();
builder.Services.AddSingleton<IEnricher, TenantIdEnricher>();

// Register the enrichment manager
builder.Services.AddScoped<EnrichmentManager>();
```

---

## Design Guidelines

### Choosing `Name`

- Use PascalCase without spaces.
- Make it descriptive and unique across all enrichers.
- This is the value referenced in `EnabledEnrichers` configuration.

### Choosing `Priority`

| Priority Range | Intended Use                                           |
| -------------- | ------------------------------------------------------ |
| 1–3            | Core request metadata (IDs, timestamps, IPs)           |
| 4–6            | Request context (headers, query parameters, user info) |
| 7–9            | Application-specific business data                     |
| 10+            | Low-priority or expensive enrichers                    |

> **Note:** The `EnrichmentManager` executes enrichers concurrently via `Task.WhenAll`, so `Priority` primarily determines the sort order, not strict sequential execution.

### Choosing `IsCritical`

| Scenario                                                       | `IsCritical`      |
| -------------------------------------------------------------- | ----------------- |
| Enricher provides optional metadata (e.g., machine info)       | `false`           |
| Enricher provides essential business context (e.g., tenant ID) | `true`            |
| Enricher calls external services (may time out)                | `false` (usually) |
| Enricher validates authentication tokens                       | `true`            |

When `IsCritical = true`:

- If the enricher fails after all retries, an `AggregateException` is thrown.
- This halts the entire enrichment pipeline for the current request.
- Upstream error-handling middleware can catch and handle this exception.

### Output Dictionary Keys

- Use descriptive PascalCase keys (e.g., `"TenantId"`, `"RegionCode"`).
- Avoid duplicating keys used by built-in enrichers (see [Built-in Enrichers](05-built-in-enrichers.md)).
- Consider grouping related data under a single key with a nested dictionary:

```csharp
return new Dictionary<string, object>
{
    { "TenantInfo", new Dictionary<string, object>
        {
            { "TenantId", tenantId },
            { "TenantName", tenantName },
            { "TenantRegion", region }
        }
    }
};
```

### Storing in `HttpContext.Items`

In addition to returning data in the output dictionary (which gets merged into `HttpContext.Items["EnrichedData"]`), you can also store data directly in `HttpContext.Items` for individual access:

```csharp
// This allows downstream code to access the value directly:
// var tenantId = context.Items["TenantId"] as string;
context.Items["TenantId"] = tenantId;
```

---

## Complete Example: Geolocation Enricher

```csharp
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Sindika.AspNet.Enrichment.Common.Interfaces;
using Sindika.AspNet.Enrichment.Common.Extensions;

namespace MyApp.Enrichers
{
    public class GeolocationEnricher : IEnricher
    {
        private readonly ILogger<GeolocationEnricher> _logger;
        private readonly IGeolocationService _geoService;

        public GeolocationEnricher(
            ILogger<GeolocationEnricher> logger,
            IGeolocationService geoService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _geoService = geoService ?? throw new ArgumentNullException(nameof(geoService));
        }

        public string Name => "Geolocation";
        public int Priority => 8;
        public bool IsCritical => false; // Non-critical — don't halt pipeline if geo lookup fails

        public async Task<Dictionary<string, object>> EnrichAsync(HttpContext context)
        {
            if (context == null)
                throw new ArgumentNullException(nameof(context));

            try
            {
                var clientIp = context.GetClientIpAddress();
                var location = await _geoService.LookupAsync(clientIp);

                var geoData = new Dictionary<string, object>
                {
                    { "Country", location.Country },
                    { "City", location.City },
                    { "Latitude", location.Latitude },
                    { "Longitude", location.Longitude }
                };

                context.Items["Geolocation"] = geoData;

                return new Dictionary<string, object>
                {
                    { "Geolocation", geoData }
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Geolocation lookup failed for request.");
                return new Dictionary<string, object>
                {
                    { "Geolocation", new Dictionary<string, object>
                        {
                            { "Country", "Unknown" },
                            { "City", "Unknown" }
                        }
                    }
                };
            }
        }
    }
}
```

**Registration:**

```csharp
builder.Services.AddSingleton<IGeolocationService, GeolocationService>();
builder.Services.AddSingleton<IEnricher, GeolocationEnricher>();
builder.Services.AddEnrichment();
```

**Configuration:**

```json
{
  "EnrichmentSettings": {
    "EnabledEnrichers": ["RequestId", "CorrelationId", "Geolocation"]
  }
}
```
