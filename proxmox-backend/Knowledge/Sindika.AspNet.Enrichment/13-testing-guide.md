# Testing Guide

This guide covers how to write unit tests and integration tests for enrichers, the enrichment pipeline, and middleware using xUnit.

---

## Prerequisites

The library includes test dependencies in its `.csproj`:

```xml
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
<PackageReference Include="xunit" Version="2.9.2" />
<PackageReference Include="xunit.assert" Version="2.9.2" />
<PackageReference Include="xunit.runner.visualstudio" Version="3.0.0" />
```

For your test project, add a reference to `Sindika.AspNet.Enrichment` and install the same test packages.

---

## Testing Individual Enrichers

### Creating a Mock HttpContext

Most enrichers require an `HttpContext`. Use `DefaultHttpContext` from `Microsoft.AspNetCore.Http`:

```csharp
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

var context = new DefaultHttpContext();

// Set request properties
context.Request.Scheme = "https";
context.Request.Host = new HostString("localhost", 5206);
context.Request.Path = "/api/users";
context.Request.QueryString = new QueryString("?page=1&size=10");

// Set headers
context.Request.Headers["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
context.Request.Headers["X-Correlation-ID"] = "test-correlation-id";
context.Request.Headers["X-Forwarded-For"] = "192.168.1.100";
context.Request.Headers["x-token"] = "my-token-value";
```

### Testing RequestIdEnricher

```csharp
using Sindika.AspNet.Enrichment.Enrichment.Enrichers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class RequestIdEnricherTests
{
    [Fact]
    public async Task EnrichAsync_ShouldReturnUniqueRequestId()
    {
        // Arrange
        var logger = NullLogger<RequestIdEnricher>.Instance;
        var enricher = new RequestIdEnricher(logger);
        var context = new DefaultHttpContext();

        // Act
        var result = await enricher.EnrichAsync(context);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.ContainsKey("RequestId"));
        Assert.IsType<string>(result["RequestId"]);
        Assert.True(Guid.TryParse(result["RequestId"].ToString(), out _));
    }

    [Fact]
    public async Task EnrichAsync_ShouldAlsoStoreInHttpContextItems()
    {
        var logger = NullLogger<RequestIdEnricher>.Instance;
        var enricher = new RequestIdEnricher(logger);
        var context = new DefaultHttpContext();

        await enricher.EnrichAsync(context);

        Assert.True(context.Items.ContainsKey("RequestId"));
        Assert.NotNull(context.Items["RequestId"]);
    }

    [Fact]
    public async Task EnrichAsync_ShouldGenerateUniqueIdPerCall()
    {
        var logger = NullLogger<RequestIdEnricher>.Instance;
        var enricher = new RequestIdEnricher(logger);

        var result1 = await enricher.EnrichAsync(new DefaultHttpContext());
        var result2 = await enricher.EnrichAsync(new DefaultHttpContext());

        Assert.NotEqual(result1["RequestId"], result2["RequestId"]);
    }

    [Fact]
    public async Task EnrichAsync_ShouldThrowIfContextIsNull()
    {
        var logger = NullLogger<RequestIdEnricher>.Instance;
        var enricher = new RequestIdEnricher(logger);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => enricher.EnrichAsync(null!)
        );
    }
}
```

### Testing CorrelationIdEnricher

```csharp
using Sindika.AspNet.Enrichment.Enrichment.Enrichers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class CorrelationIdEnricherTests
{
    [Fact]
    public async Task EnrichAsync_ShouldExtractCorrelationIdFromHeader()
    {
        var logger = NullLogger<CorrelationIdEnricher>.Instance;
        var enricher = new CorrelationIdEnricher(logger);
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Correlation-ID"] = "existing-id-123";

        var result = await enricher.EnrichAsync(context);

        Assert.Equal("existing-id-123", result["CorrelationId"]);
    }

    [Fact]
    public async Task EnrichAsync_ShouldGenerateNewIdIfHeaderMissing()
    {
        var logger = NullLogger<CorrelationIdEnricher>.Instance;
        var enricher = new CorrelationIdEnricher(logger);
        var context = new DefaultHttpContext();

        var result = await enricher.EnrichAsync(context);

        Assert.True(result.ContainsKey("CorrelationId"));
        Assert.True(Guid.TryParse(result["CorrelationId"].ToString(), out _));
    }

    [Fact]
    public async Task EnrichAsync_ShouldUseCustomHeaderName()
    {
        var logger = NullLogger<CorrelationIdEnricher>.Instance;
        var enricher = new CorrelationIdEnricher(logger, "X-My-Trace-ID");
        var context = new DefaultHttpContext();
        context.Request.Headers["X-My-Trace-ID"] = "custom-trace-id";

        var result = await enricher.EnrichAsync(context);

        Assert.Equal("custom-trace-id", result["CorrelationId"]);
    }
}
```

### Testing ClientInfoEnricher

```csharp
using Sindika.AspNet.Enrichment.Enrichment.Enrichers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

public class ClientInfoEnricherTests
{
    [Fact]
    public async Task EnrichAsync_ShouldParseUserAgent()
    {
        var logger = NullLogger<ClientInfoEnricher>.Instance;
        var enricher = new ClientInfoEnricher(logger);
        var context = new DefaultHttpContext();
        context.Request.Headers["User-Agent"] =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0";

        var result = await enricher.EnrichAsync(context);

        Assert.True(result.ContainsKey("ClientInfo"));
        var clientInfo = result["ClientInfo"] as Dictionary<string, object>;
        Assert.NotNull(clientInfo);
        Assert.True(clientInfo!.ContainsKey("OperatingSystem"));
        Assert.True(clientInfo.ContainsKey("Browser"));
        Assert.True(clientInfo.ContainsKey("Device"));
        Assert.True(clientInfo.ContainsKey("UserAgent"));
    }

    [Fact]
    public async Task EnrichAsync_ShouldReturnUnknownIfNoUserAgent()
    {
        var logger = NullLogger<ClientInfoEnricher>.Instance;
        var enricher = new ClientInfoEnricher(logger);
        var context = new DefaultHttpContext();

        var result = await enricher.EnrichAsync(context);

        var clientInfo = result["ClientInfo"] as Dictionary<string, object>;
        Assert.Equal("Unknown", clientInfo!["OperatingSystem"]);
        Assert.Equal("Unknown", clientInfo["Browser"]);
    }
}
```

---

## Testing EnrichmentManager

### Setting Up Services

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sindika.AspNet.Enrichment;
using Sindika.AspNet.Enrichment.Configuration;
using Sindika.AspNet.Enrichment.Enrichment.Managers;
using Xunit;

public class EnrichmentManagerTests
{
    private ServiceProvider BuildServiceProvider(List<string> enabledEnrichers)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEnrichment();
        services.Configure<EnrichmentSettings>(options =>
        {
            options.EnabledEnrichers = enabledEnrichers;
            options.MaxRetries = 1;
            options.RetryBaseDelayMilliseconds = 10;
            options.EnableDebugLogging = false;
        });

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task EnrichAsync_ShouldEnrichWithEnabledEnrichers()
    {
        var sp = BuildServiceProvider(new List<string> { "RequestId", "CorrelationId" });
        using var scope = sp.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<EnrichmentManager>();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        var result = await manager.EnrichAsync(context);

        Assert.True(result.ContainsKey("RequestId"));
        Assert.True(result.ContainsKey("CorrelationId"));
    }

    [Fact]
    public async Task EnrichAsync_ShouldReturnEmptyIfNoEnrichersEnabled()
    {
        var sp = BuildServiceProvider(new List<string>());
        using var scope = sp.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<EnrichmentManager>();
        var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        var result = await manager.EnrichAsync(context);

        Assert.Empty(result);
    }
}
```

---

## Testing Middleware

### Testing EnrichmentMiddleware

```csharp
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Sindika.AspNet.Enrichment;
using Sindika.AspNet.Enrichment.Configuration;
using Sindika.AspNet.Enrichment.Enrichment.Middleware;
using Xunit;

public class EnrichmentMiddlewareTests
{
    [Fact]
    public async Task Middleware_ShouldAttachEnrichedDataToContext()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddEnrichment();
        services.Configure<EnrichmentSettings>(options =>
        {
            options.EnabledEnrichers = new List<string> { "RequestId" };
            options.MaxRetries = 1;
        });
        var serviceProvider = services.BuildServiceProvider();

        var context = new DefaultHttpContext
        {
            RequestServices = serviceProvider.CreateScope().ServiceProvider
        };

        bool nextCalled = false;
        var middleware = new EnrichmentMiddleware(
            next: _ => { nextCalled = true; return Task.CompletedTask; },
            logger: serviceProvider.GetRequiredService<ILogger<EnrichmentMiddleware>>()
        );

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        Assert.True(context.Items.ContainsKey("EnrichedData"));
        Assert.True(nextCalled);

        var enrichedData = context.Items["EnrichedData"] as Dictionary<string, object>;
        Assert.NotNull(enrichedData);
        Assert.True(enrichedData!.ContainsKey("RequestId"));
    }
}
```

---

## Testing with EnricherOutputValidator

Use `EnricherOutputValidator` to validate enricher outputs in tests:

```csharp
using Sindika.AspNet.Enrichment.Enrichment.Validators;
using Xunit;

public class EnricherOutputValidationTests
{
    [Fact]
    public async Task RequestIdEnricher_OutputShouldHaveRequiredKeys()
    {
        var enricher = new RequestIdEnricher(NullLogger<RequestIdEnricher>.Instance);
        var context = new DefaultHttpContext();

        var output = await enricher.EnrichAsync(context);

        var missingKeys = EnricherOutputValidator.ValidateRequiredKeys(
            output, new[] { "RequestId" });
        Assert.Empty(missingKeys);
    }

    [Fact]
    public async Task RequestIdEnricher_OutputShouldHaveNonNullValues()
    {
        var enricher = new RequestIdEnricher(NullLogger<RequestIdEnricher>.Instance);
        var context = new DefaultHttpContext();

        var output = await enricher.EnrichAsync(context);

        var nullKeys = EnricherOutputValidator.ValidateNonNullValues(output);
        Assert.Empty(nullKeys);
    }

    [Fact]
    public async Task RequestIdEnricher_OutputShouldBeValidGuid()
    {
        var enricher = new RequestIdEnricher(NullLogger<RequestIdEnricher>.Instance);
        var context = new DefaultHttpContext();

        var output = await enricher.EnrichAsync(context);

        var invalidKeys = EnricherOutputValidator.ValidateWithPredicate(
            output,
            kvp => kvp.Key == "RequestId" && Guid.TryParse(kvp.Value?.ToString(), out _)
        );
        Assert.Empty(invalidKeys);
    }
}
```

---

## Testing Custom Enrichers

```csharp
public class TenantIdEnricherTests
{
    [Fact]
    public async Task EnrichAsync_ShouldExtractTenantIdFromHeader()
    {
        var enricher = new TenantIdEnricher(NullLogger<TenantIdEnricher>.Instance);
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Tenant-ID"] = "tenant-abc";

        var result = await enricher.EnrichAsync(context);

        Assert.Equal("tenant-abc", result["TenantId"]);
        Assert.Equal("tenant-abc", context.Items["TenantId"]);
    }

    [Fact]
    public async Task EnrichAsync_ShouldDefaultWhenHeaderMissing()
    {
        var enricher = new TenantIdEnricher(NullLogger<TenantIdEnricher>.Instance);
        var context = new DefaultHttpContext();

        var result = await enricher.EnrichAsync(context);

        Assert.Equal("default", result["TenantId"]);
    }

    [Fact]
    public void Properties_ShouldReturnCorrectValues()
    {
        var enricher = new TenantIdEnricher(NullLogger<TenantIdEnricher>.Instance);

        Assert.Equal("TenantId", enricher.Name);
        Assert.Equal(1, enricher.Priority);
        Assert.True(enricher.IsCritical);
    }
}
```
