# Method Not Allowed Exceptions (HTTP 405)

Method Not Allowed exceptions indicate that the HTTP method used in the request is not allowed for the target resource.

## Namespace

```csharp
using Sindika.AspNet.Exceptions.MethodNotAllowed;
```

---

## MethodNotAllowedException

The exception for indicating that the HTTP method is not supported for the requested resource.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.MethodNotAllowed
{
    public class MethodNotAllowedException : BaseException
    {
        public MethodNotAllowedException(string code, string message)
            : base(HttpStatusCode.MethodNotAllowed, code, message)
        {
        }
    }
}
```

### Properties

| Property        | Value                  |
| --------------- | ---------------------- |
| **HTTP Status** | 405 Method Not Allowed |

---

## Usage Examples

### Basic Usage

```csharp
using Sindika.AspNet.Exceptions.MethodNotAllowed;

public void ValidateHttpMethod(HttpContext context, params string[] allowedMethods)
{
    var method = context.Request.Method;

    if (!allowedMethods.Contains(method, StringComparer.OrdinalIgnoreCase))
    {
        throw new MethodNotAllowedException(
            "ERR-METHOD-405",
            $"HTTP method '{method}' is not allowed. Allowed methods: {string.Join(", ", allowedMethods)}");
    }
}
```

### Read-Only Resource

```csharp
using Sindika.AspNet.Exceptions.MethodNotAllowed;

[ApiController]
[Route("api/[controller]")]
public class AuditLogsController : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AuditLog>>> GetLogs()
    {
        return Ok(await _auditService.GetLogsAsync());
    }

    // Explicitly block modification attempts
    [HttpPost]
    [HttpPut]
    [HttpDelete]
    public IActionResult BlockModification()
    {
        throw new MethodNotAllowedException(
            "ERR-METHOD-405",
            "Audit logs are read-only and cannot be modified.");
    }
}
```

### API Versioning Scenario

```csharp
using Sindika.AspNet.Exceptions.MethodNotAllowed;

public class DeprecatedEndpointMiddleware
{
    private readonly RequestDelegate _next;
    private readonly HashSet<string> _deprecatedEndpoints;

    public DeprecatedEndpointMiddleware(RequestDelegate next)
    {
        _next = next;
        _deprecatedEndpoints = new HashSet<string>
        {
            "/api/v1/users/bulk-delete",
            "/api/v1/orders/legacy"
        };
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower();

        if (_deprecatedEndpoints.Contains(path))
        {
            throw new MethodNotAllowedException(
                "ERR-DEPRECATED-405",
                $"This endpoint has been deprecated. Please use API v2.");
        }

        await _next(context);
    }
}
```

### Resource State Validation

```csharp
using Sindika.AspNet.Exceptions.MethodNotAllowed;

public class OrderService
{
    public async Task CancelOrderAsync(Guid orderId)
    {
        var order = await _repository.GetByIdAsync(orderId);

        // Cannot cancel already shipped orders
        if (order.Status == OrderStatus.Shipped)
        {
            throw new MethodNotAllowedException(
                "ERR-ORDER-405",
                "Cannot cancel an order that has already been shipped.");
        }

        // Cannot cancel completed orders
        if (order.Status == OrderStatus.Completed)
        {
            throw new MethodNotAllowedException(
                "ERR-ORDER-405",
                "Cannot cancel a completed order.");
        }

        order.Status = OrderStatus.Cancelled;
        await _repository.UpdateAsync(order);
    }

    public async Task ModifyOrderAsync(Guid orderId, ModifyOrderRequest request)
    {
        var order = await _repository.GetByIdAsync(orderId);

        // Cannot modify locked orders
        if (order.IsLocked)
        {
            throw new MethodNotAllowedException(
                "ERR-ORDER-405",
                "This order is locked and cannot be modified.");
        }

        // Apply modifications...
    }
}
```

---

## Middleware Example

```csharp
using Sindika.AspNet.Exceptions.MethodNotAllowed;

public class MethodValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly Dictionary<string, string[]> _allowedMethods;

    public MethodValidationMiddleware(RequestDelegate next)
    {
        _next = next;
        _allowedMethods = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "/api/health", new[] { "GET" } },
            { "/api/version", new[] { "GET" } },
            { "/api/webhooks", new[] { "POST" } }
        };
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value;
        var method = context.Request.Method;

        if (path != null && _allowedMethods.TryGetValue(path, out var allowed))
        {
            if (!allowed.Contains(method, StringComparer.OrdinalIgnoreCase))
            {
                context.Response.Headers["Allow"] = string.Join(", ", allowed);

                throw new MethodNotAllowedException(
                    "ERR-METHOD-405",
                    $"Method {method} not allowed for {path}. Allowed: {string.Join(", ", allowed)}");
            }
        }

        await _next(context);
    }
}
```

---

## Error Code Summary

| Error Code       | Exception Class             | Description                              |
| ---------------- | --------------------------- | ---------------------------------------- |
| `ERR-METHOD-405` | `MethodNotAllowedException` | HTTP method not allowed (suggested code) |

---

## Best Practices

### 1. Include Allow Header

When returning 405, include the `Allow` header with permitted methods:

```csharp
public void HandleMethodNotAllowed(HttpContext context, string[] allowedMethods)
{
    context.Response.Headers["Allow"] = string.Join(", ", allowedMethods);

    throw new MethodNotAllowedException(
        "ERR-METHOD-405",
        $"Method not allowed. Permitted methods: {string.Join(", ", allowedMethods)}");
}
```

### 2. Provide Clear Guidance

```csharp
// Good: Tells user what to do
throw new MethodNotAllowedException(
    "ERR-METHOD-405",
    "POST method is not allowed for this resource. Use PUT to update or DELETE to remove.");

// Less helpful
throw new MethodNotAllowedException("ERR-METHOD-405", "Method not allowed");
```

### 3. Consider Resource State

Use 405 when the method is never allowed, or when the current resource state prevents the operation:

```csharp
// Method never allowed for this endpoint
throw new MethodNotAllowedException("ERR-METHOD-405", "DELETE is not supported for this endpoint.");

// Method not allowed due to resource state
throw new MethodNotAllowedException("ERR-ORDER-405", "Cannot modify a finalized order.");
```
