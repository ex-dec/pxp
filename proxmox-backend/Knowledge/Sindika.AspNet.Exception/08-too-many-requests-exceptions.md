# Too Many Requests Exceptions (HTTP 429)

Too Many Requests exceptions indicate that the user has sent too many requests in a given amount of time ("rate limiting").

## Namespace

```csharp
using Sindika.AspNet.Exceptions.TooManyRequests;
```

---

## TooManyRequestsException (Base Class)

The base class for all 429 Too Many Requests exceptions.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.TooManyRequests
{
    public class TooManyRequestsException : BaseException
    {
        public TooManyRequestsException(string code, string message)
            : base(HttpStatusCode.TooManyRequests, code, message)
        {
        }
    }
}
```

### Usage

```csharp
// For custom rate limiting scenarios
throw new TooManyRequestsException("ERR-RATE-CUSTOM", "Custom rate limit exceeded message");
```

---

## Rate Limit Exceptions

### RateLimitExceededException

General rate limit exceeded exception.

| Property        | Value                                                    |
| --------------- | -------------------------------------------------------- |
| **Error Code**  | `ERR-RATE-001`                                           |
| **Message**     | You have made too many requests. Please try again later. |
| **HTTP Status** | 429 Too Many Requests                                    |

```csharp
public class RateLimitExceededException : TooManyRequestsException
{
    public RateLimitExceededException()
        : base("ERR-RATE-001", "You have made too many requests. Please try again later.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task ValidateRateLimit(string clientId)
{
    var requestCount = await _cache.GetAsync<int>($"rate:{clientId}");

    if (requestCount >= _options.MaxRequestsPerMinute)
    {
        throw new RateLimitExceededException();
    }

    await _cache.IncrementAsync($"rate:{clientId}");
}
```

---

### RateLimitExceededEndpointException

Thrown when the rate limit for a specific endpoint is exceeded.

| Property        | Value                                                                 |
| --------------- | --------------------------------------------------------------------- |
| **Error Code**  | `ERR-RATE-002`                                                        |
| **Message**     | You have exceeded the rate limit for this endpoint. Please slow down. |
| **HTTP Status** | 429 Too Many Requests                                                 |

```csharp
public class RateLimitExceededEndpointException : TooManyRequestsException
{
    public RateLimitExceededEndpointException()
        : base("ERR-RATE-002",
               "You have exceeded the rate limit for this endpoint. Please slow down.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task ValidateEndpointRateLimit(string clientId, string endpoint)
{
    var key = $"rate:{clientId}:{endpoint}";
    var requestCount = await _cache.GetAsync<int>(key);

    var endpointLimit = GetEndpointLimit(endpoint);

    if (requestCount >= endpointLimit)
    {
        throw new RateLimitExceededEndpointException();
    }

    await _cache.IncrementAsync(key, TimeSpan.FromMinutes(1));
}
```

---

### RateLimitExceededIPException

Thrown when the rate limit for an IP address is exceeded.

| Property        | Value                                                         |
| --------------- | ------------------------------------------------------------- |
| **Error Code**  | `ERR-RATE-003`                                                |
| **Message**     | Your IP address has exceeded the rate limit. Try again later. |
| **HTTP Status** | 429 Too Many Requests                                         |

```csharp
public class RateLimitExceededIPException : TooManyRequestsException
{
    public RateLimitExceededIPException()
        : base("ERR-RATE-003",
               "Your IP address has exceeded the rate limit. Try again later.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task ValidateIPRateLimit(HttpContext context)
{
    var ipAddress = context.Connection.RemoteIpAddress?.ToString();

    if (string.IsNullOrEmpty(ipAddress))
        return;

    var key = $"rate:ip:{ipAddress}";
    var requestCount = await _cache.GetAsync<int>(key);

    if (requestCount >= _options.MaxRequestsPerIPPerMinute)
    {
        _logger.LogWarning("IP rate limit exceeded for {IP}", ipAddress);
        throw new RateLimitExceededIPException();
    }

    await _cache.IncrementAsync(key, TimeSpan.FromMinutes(1));
}
```

---

### RateLimitExceededUserException

Thrown when the rate limit for a specific user account is exceeded.

| Property        | Value                                                                  |
| --------------- | ---------------------------------------------------------------------- |
| **Error Code**  | `ERR-RATE-004`                                                         |
| **Message**     | Your account has exceeded the rate limit. Please wait before retrying. |
| **HTTP Status** | 429 Too Many Requests                                                  |

```csharp
public class RateLimitExceededUserException : TooManyRequestsException
{
    public RateLimitExceededUserException()
        : base("ERR-RATE-004",
               "Your account has exceeded the rate limit. Please wait before retrying.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task ValidateUserRateLimit(ClaimsPrincipal user)
{
    var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    if (string.IsNullOrEmpty(userId))
        return;

    var key = $"rate:user:{userId}";
    var requestCount = await _cache.GetAsync<int>(key);

    // Get user's rate limit tier
    var userTier = await GetUserTierAsync(userId);
    var limit = GetLimitForTier(userTier);

    if (requestCount >= limit)
    {
        throw new RateLimitExceededUserException();
    }

    await _cache.IncrementAsync(key, TimeSpan.FromMinutes(1));
}
```

---

### BurstRateLimitExceededException

Thrown when the burst rate limit (sudden spike in requests) is exceeded.

| Property        | Value                                                                       |
| --------------- | --------------------------------------------------------------------------- |
| **Error Code**  | `ERR-RATE-005`                                                              |
| **Message**     | You have exceeded the allowed burst rate. Please try again after some time. |
| **HTTP Status** | 429 Too Many Requests                                                       |

```csharp
public class BurstRateLimitExceededException : TooManyRequestsException
{
    public BurstRateLimitExceededException()
        : base("ERR-RATE-005",
               "You have exceeded the allowed burst rate. Please try again after some time.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task ValidateBurstLimit(string clientId)
{
    var key = $"burst:{clientId}";
    var recentRequests = await _cache.GetAsync<int>(key);

    // Burst limit: max 10 requests per second
    if (recentRequests >= _options.BurstLimit)
    {
        throw new BurstRateLimitExceededException();
    }

    await _cache.IncrementAsync(key, TimeSpan.FromSeconds(1));
}
```

---

## Error Code Summary

| Error Code     | Exception Class                      | Description                  |
| -------------- | ------------------------------------ | ---------------------------- |
| `ERR-RATE-001` | `RateLimitExceededException`         | General rate limit exceeded  |
| `ERR-RATE-002` | `RateLimitExceededEndpointException` | Endpoint-specific rate limit |
| `ERR-RATE-003` | `RateLimitExceededIPException`       | IP-based rate limit          |
| `ERR-RATE-004` | `RateLimitExceededUserException`     | User account rate limit      |
| `ERR-RATE-005` | `BurstRateLimitExceededException`    | Burst/spike rate limit       |

---

## Complete Rate Limiting Service Example

```csharp
using Sindika.AspNet.Exceptions.TooManyRequests;
using Microsoft.Extensions.Caching.Distributed;

public class RateLimitingService
{
    private readonly IDistributedCache _cache;
    private readonly RateLimitOptions _options;
    private readonly ILogger<RateLimitingService> _logger;

    public RateLimitingService(
        IDistributedCache cache,
        IOptions<RateLimitOptions> options,
        ILogger<RateLimitingService> logger)
    {
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task ValidateRequestAsync(HttpContext context)
    {
        var clientId = GetClientId(context);
        var endpoint = context.Request.Path.Value ?? "";
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // Check burst limit first (strictest)
        await CheckBurstLimitAsync(clientId);

        // Check IP-based rate limit
        await CheckIPLimitAsync(ipAddress);

        // Check user-based rate limit (if authenticated)
        if (!string.IsNullOrEmpty(userId))
        {
            await CheckUserLimitAsync(userId);
        }

        // Check endpoint-specific rate limit
        await CheckEndpointLimitAsync(clientId, endpoint);

        // Check general rate limit
        await CheckGeneralLimitAsync(clientId);
    }

    private async Task CheckBurstLimitAsync(string clientId)
    {
        var key = $"burst:{clientId}";
        var count = await IncrementAndGetAsync(key, TimeSpan.FromSeconds(1));

        if (count > _options.BurstLimit)
        {
            _logger.LogWarning("Burst limit exceeded for client {ClientId}", clientId);
            throw new BurstRateLimitExceededException();
        }
    }

    private async Task CheckIPLimitAsync(string ipAddress)
    {
        var key = $"rate:ip:{ipAddress}";
        var count = await IncrementAndGetAsync(key, TimeSpan.FromMinutes(1));

        if (count > _options.IPLimit)
        {
            _logger.LogWarning("IP rate limit exceeded for {IP}", ipAddress);
            throw new RateLimitExceededIPException();
        }
    }

    private async Task CheckUserLimitAsync(string userId)
    {
        var key = $"rate:user:{userId}";
        var count = await IncrementAndGetAsync(key, TimeSpan.FromMinutes(1));

        if (count > _options.UserLimit)
        {
            _logger.LogWarning("User rate limit exceeded for user {UserId}", userId);
            throw new RateLimitExceededUserException();
        }
    }

    private async Task CheckEndpointLimitAsync(string clientId, string endpoint)
    {
        var key = $"rate:endpoint:{clientId}:{endpoint}";
        var count = await IncrementAndGetAsync(key, TimeSpan.FromMinutes(1));

        var limit = GetEndpointLimit(endpoint);
        if (count > limit)
        {
            _logger.LogWarning("Endpoint rate limit exceeded for {Endpoint}", endpoint);
            throw new RateLimitExceededEndpointException();
        }
    }

    private async Task CheckGeneralLimitAsync(string clientId)
    {
        var key = $"rate:general:{clientId}";
        var count = await IncrementAndGetAsync(key, TimeSpan.FromMinutes(1));

        if (count > _options.GeneralLimit)
        {
            _logger.LogWarning("General rate limit exceeded for client {ClientId}", clientId);
            throw new RateLimitExceededException();
        }
    }

    private async Task<int> IncrementAndGetAsync(string key, TimeSpan expiry)
    {
        var value = await _cache.GetStringAsync(key);
        var count = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
        count++;

        await _cache.SetStringAsync(key, count.ToString(), new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiry
        });

        return count;
    }

    private string GetClientId(HttpContext context)
    {
        // Try API key first
        if (context.Request.Headers.TryGetValue("X-API-Key", out var apiKey))
            return $"api:{apiKey}";

        // Fall back to user ID
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
            return $"user:{userId}";

        // Fall back to IP
        return $"ip:{context.Connection.RemoteIpAddress}";
    }

    private int GetEndpointLimit(string endpoint)
    {
        // Configure different limits for different endpoints
        return endpoint switch
        {
            "/api/search" => 30,
            "/api/export" => 5,
            "/api/ai/generate" => 10,
            _ => _options.EndpointLimit
        };
    }
}

public class RateLimitOptions
{
    public int BurstLimit { get; set; } = 10;        // Per second
    public int IPLimit { get; set; } = 100;          // Per minute
    public int UserLimit { get; set; } = 200;        // Per minute
    public int EndpointLimit { get; set; } = 60;     // Per minute
    public int GeneralLimit { get; set; } = 1000;    // Per minute
}
```

---

## Rate Limiting Middleware

```csharp
public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;

    public RateLimitingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, RateLimitingService rateLimitingService)
    {
        // Skip rate limiting for certain paths
        if (ShouldSkipRateLimiting(context.Request.Path))
        {
            await _next(context);
            return;
        }

        await rateLimitingService.ValidateRequestAsync(context);
        await _next(context);
    }

    private bool ShouldSkipRateLimiting(PathString path)
    {
        var skipPaths = new[] { "/health", "/ready", "/metrics" };
        return skipPaths.Any(p => path.StartsWithSegments(p));
    }
}
```

---

## Best Practices

### 1. Include Retry-After Header

```csharp
public void HandleRateLimitExceeded(HttpContext context, int retryAfterSeconds)
{
    context.Response.Headers["Retry-After"] = retryAfterSeconds.ToString();
    context.Response.Headers["X-RateLimit-Limit"] = "100";
    context.Response.Headers["X-RateLimit-Remaining"] = "0";
    context.Response.Headers["X-RateLimit-Reset"] = DateTimeOffset.UtcNow
        .AddSeconds(retryAfterSeconds).ToUnixTimeSeconds().ToString();

    throw new RateLimitExceededException();
}
```

### 2. Use Appropriate Exception Types

```csharp
// For general API abuse
throw new RateLimitExceededException();

// For specific expensive endpoints
throw new RateLimitExceededEndpointException();

// For suspected DDoS from single IP
throw new RateLimitExceededIPException();

// For authenticated user abuse
throw new RateLimitExceededUserException();

// For sudden spikes
throw new BurstRateLimitExceededException();
```

### 3. Log Rate Limit Violations

```csharp
_logger.LogWarning(
    "Rate limit exceeded: Type={LimitType}, ClientId={ClientId}, IP={IP}, Endpoint={Endpoint}",
    "user",
    clientId,
    ipAddress,
    endpoint);
```
