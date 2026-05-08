# Installation and Setup

## Prerequisites

- **.NET 9 SDK** — Download from [Microsoft's official site](https://dotnet.microsoft.com/download).
- **NuGet Package Manager** — Access to the NuGet feed hosting the package.
- **ASP.NET Core project** — A web application project targeting .NET 9.

---

## Step 1: Install the NuGet Package

### Via .NET CLI

```bash
dotnet add package Sindika.AspNet.Enrichment
```

### Via Package Manager Console

```powershell
Install-Package Sindika.AspNet.Enrichment
```

### Via PackageReference (`.csproj`)

```xml
<PackageReference Include="Sindika.AspNet.Enrichment" Version="1.1.0" />
```

---

## Step 2: Configure `appsettings.json`

Add the `EnrichmentSettings` section to your `appsettings.json`:

```json
{
  "EnrichmentSettings": {
    "EnabledEnrichers": [
      "RequestId",
      "CorrelationId",
      "RequestUrl",
      "ClientIp",
      "RequestTime",
      "ClientInfo",
      "UserInformation",
      "MachineInformation",
      "HttpHeader",
      "QueryParameter"
    ],
    "MaxRetries": 3,
    "RetryBaseDelayMilliseconds": 100,
    "EnableDebugLogging": true,
    "BatchProcessing": {
      "MaxBatchSize": 15,
      "MaxQueueSize": 200,
      "MaxConcurrentBatches": 5,
      "BatchIntervalMilliseconds": 100
    }
  }
}
```

> **Note:** Only enrichers listed in `EnabledEnrichers` will be executed. The names must match the `Name` property of each enricher class (e.g., `"RequestId"`, `"CorrelationId"`).

---

## Step 3: Register Services in `Program.cs`

```csharp
using Sindika.AspNet.Enrichment;
using Sindika.AspNet.Enrichment.Configuration;
using Sindika.AspNet.Enrichment.Enrichment.Middleware;

var builder = WebApplication.CreateBuilder(args);

// 1. Bind EnrichmentSettings from appsettings.json
builder.Services.Configure<EnrichmentSettings>(
    builder.Configuration.GetSection("EnrichmentSettings")
);

// 2. Register all enrichment services (auto-discovers IEnricher implementations)
builder.Services.AddEnrichment();

var app = builder.Build();

// 3. Add the enrichment middleware to the HTTP pipeline
app.UseMiddleware<EnrichmentMiddleware>();

// ... other middleware and endpoints ...

app.Run();
```

### What `AddEnrichment()` Does

The `AddEnrichment()` extension method performs the following registrations:

1. **Registers `EnrichmentManager`** as a scoped service.
2. **Scans the assembly** containing `IEnricher` using Scrutor to find all classes implementing `IEnricher`.
3. **Registers all discovered enrichers** as singletons under the `IEnricher` interface.
4. **Registers a factory** (`Func<IEnumerable<IEnricher>>`) for dynamic enricher resolution.

---

## Step 4: Access Enriched Data in Endpoints

After the `EnrichmentMiddleware` runs, enriched data is available in `HttpContext.Items["EnrichedData"]` as a `Dictionary<string, object>`.

```csharp
app.MapGet("/weatherforecast", async (HttpContext context) =>
{
    var forecast = new[]
    {
        new { Date = DateTime.Now, TemperatureC = 20, Summary = "Cool" }
    };

    // Retrieve enriched data from HttpContext.Items
    var enrichedData = context.Items["EnrichedData"] as Dictionary<string, object>;

    return new { Forecast = forecast, EnrichedData = enrichedData };
});
```

### Example Enriched Data Output

When all enrichers are enabled, the enriched data looks like this:

```json
{
  "enrichedData": {
    "RequestId": "01d7b245-fccd-4739-be82-e84b9fc660d6",
    "CorrelationId": "b216b679-4749-495f-89d9-99ee1303a9c8",
    "RequestStartTime": "2024-12-25T02:31:36.606202Z",
    "RequestUrl": "http://localhost:5206/weatherforecast?a=2",
    "ClientIp": "::1",
    "UserInfo": {
      "IsAuthenticated": false,
      "UserName": "Anonymous",
      "Claims": {}
    },
    "ClientInfo": {
      "OperatingSystem": "Windows 10",
      "Browser": "Chrome 131.0",
      "Device": "Other",
      "UserAgent": "Mozilla/5.0 ..."
    },
    "MachineInfo": {
      "MachineName": "DESKTOP-OBNDKRQ",
      "OSVersion": "Microsoft Windows NT 10.0.22631.0",
      "ProcessorCount": 20,
      "Is64BitProcess": true,
      "DotNetVersion": "9.0.0",
      "ThreadId": 11,
      "TotalMemory": 10893520
    },
    "HttpHeaders": {
      "Accept": "text/html,...",
      "Host": "localhost:5206",
      "User-Agent": "Mozilla/5.0 ..."
    },
    "QueryParams": {
      "a": "2"
    }
  }
}
```

---

## Step 5 (Alternative): Use Batch Enrichment Middleware

For high-throughput scenarios, use `BatchEnrichmentMiddleware` instead of `EnrichmentMiddleware`:

```csharp
using Sindika.AspNet.Enrichment.Enrichment.Middleware;

// Replace EnrichmentMiddleware with BatchEnrichmentMiddleware
app.UseMiddleware<BatchEnrichmentMiddleware>();
```

The batch middleware queues incoming requests and processes them in configurable batches. See the [Batch Processing](07-batch-processing.md) documentation for details.

---

## Quick Reference: Required `using` Statements

```csharp
// Service registration
using Sindika.AspNet.Enrichment;                           // AddEnrichment()
using Sindika.AspNet.Enrichment.Configuration;             // EnrichmentSettings

// Middleware
using Sindika.AspNet.Enrichment.Enrichment.Middleware;     // EnrichmentMiddleware, BatchEnrichmentMiddleware

// Enricher interface (for custom enrichers)
using Sindika.AspNet.Enrichment.Common.Interfaces;         // IEnricher

// Extensions
using Sindika.AspNet.Enrichment.Common.Extensions;         // HttpContextExtensions

// Utilities
using Sindika.AspNet.Enrichment.Common.Utilities;          // RetryPolicies

// Managers (rarely used directly)
using Sindika.AspNet.Enrichment.Enrichment.Managers;       // EnrichmentManager, BatchEnrichmentManager

// Validators
using Sindika.AspNet.Enrichment.Enrichment.Validators;     // EnricherOutputValidator

// Metrics
using Sindika.AspNet.Enrichment.Metrics;                   // EnrichmentMetrics
```
