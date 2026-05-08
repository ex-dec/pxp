# Middleware Pipeline

## Introduction

The middleware pipeline defines the order in which HTTP requests are processed before reaching controllers and after responses are generated. The boilerplate uses a combination of custom middleware and Sindika library middleware. The order of middleware registration is critical—changing it can break authentication, error handling, or request processing.

---

## Middleware Execution Order

Middleware executes in the order it is registered in `Program.cs`. The request flows top-to-bottom on the way in, and bottom-to-top on the way out.

```
Request ──►
  ┌─────────────────────────────────────────────┐
  │ 1. CORS Middleware                          │
  │ 2. EnabledBufferingMiddleware               │
  │ 3. GlobalExceptionMiddleware                │
  │ 4. AuthenticationMiddleware (Sindika)        │
  │ 5. AuthorizationMiddleware (Sindika)         │
  │ 6. TransactionOptionMiddleware              │
  │ 7. InputValidationMiddleware (Sindika)       │
  │                                             │
  │         ┌──────────────────────┐            │
  │         │    Controller        │            │
  │         │    Action Method     │            │
  │         └──────────────────────┘            │
  └─────────────────────────────────────────────┘
                                          ◄── Response
```

### Registration in `Program.cs`

```csharp
app.UseCors();
app.UseMiddleware<EnabledBufferingMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<AuthenticationMiddleware>();
app.UseMiddleware<AuthorizationMiddleware>();
app.UseMiddleware<TransactionOptionMiddleware>();
app.UseMiddleware<InputValidationMiddleware>();
```

---

## 1. CORS Middleware

**Source:** ASP.NET Core built-in  
**Purpose:** Applies Cross-Origin Resource Sharing headers.

Configured via `CorsExtensions.AddCustomCors()`. By default, allows all origins, methods, and headers.

---

## 2. EnabledBufferingMiddleware

**Source:** Custom (`API/Middlewares/EnabledBufferingMiddleware.cs`)  
**Purpose:** Enables request body re-reading by subsequent middleware.

```csharp
public class EnabledBufferingMiddleware
{
    private readonly RequestDelegate _next;

    public EnabledBufferingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Request.EnableBuffering();
        await _next(context);
    }
}
```

### Why It's Needed

By default, ASP.NET Core request bodies can only be read once. Since the `InputValidationMiddleware` and `TransactionOptionMiddleware` both need to read the request body before the controller does, buffering must be enabled first.

> **Critical:** This middleware must be registered **before** any middleware that reads the request body.

---

## 3. GlobalExceptionMiddleware

**Source:** Custom (`API/Middlewares/GlobalExceptionMiddleware.cs`)  
**Purpose:** Catches all unhandled exceptions from downstream middleware and controllers, maps them to appropriate HTTP status codes, and returns standardized error responses.

### Exception Mapping

| Exception Type                       | HTTP Status | Error Code                    | Source Library             |
| ------------------------------------ | ----------- | ----------------------------- | -------------------------- |
| `UnauthorizedAccessAttemptException` | 401         | `ERR-001-UNAUTHORIZED`        | `Sindika.AspNet.Exception` |
| `UnauthorizedApiKeyException`        | 401         | `ERR-0010-UNAUTHORIZED`       | `Sindika.AspNet.Exception` |
| `ForbiddenAccessException`           | 403         | `ERR-002-FORBIDDEN`           | `Sindika.AspNet.Exception` |
| `NotFoundException`                  | 404         | `ERR-003-NOTFOUND`            | `Sindika.AspNet.Exception` |
| `BadRequestException`                | 400         | `ERR-004-BADREQUEST`          | `Sindika.AspNet.Exception` |
| `InternalServerErrorException`       | 500         | `ERR-005-INTERNALSERVERERROR` | `Sindika.AspNet.Exception` |
| `TimeoutException`                   | 408         | `ERR-006-TIMEOUT`             | System                     |
| `InvalidOperationException`          | 400         | `ERR-007-INVALIDOPERATION`    | System                     |
| `ArgumentNullException`              | 400         | `ERR-008-ARGUMENTNULL`        | System                     |
| `ArgumentException`                  | 400         | `ERR-009-ARGUMENTEXCEPTION`   | System                     |
| `Exception` (catch-all)              | 500         | `ERR-999-UNHANDLED`           | System                     |

### Error Response Format

```json
{
  "success": false,
  "code": "ERR-003-NOTFOUND",
  "message": "Entity not found.",
  "data": null,
  "error": null
}
```

### Implementation Pattern

```csharp
public async Task InvokeAsync(HttpContext context)
{
    try
    {
        await _next(context);
    }
    catch (NotFoundException ex)
    {
        _logger.LogWarning(ex, "Not found: {Message}", ex.Message);
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(
            ResponseHelper.Error<object, object>(null, "ERR-003-NOTFOUND", ex.Message));
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(
            ResponseHelper.Error<object, object>(null, "ERR-999-UNHANDLED", ex.Message));
    }
}
```

> **Important:** This middleware wraps the entire downstream pipeline. Any exception thrown by controllers, services, or other middleware will be caught and formatted as a standardized error response.

---

## 4. AuthenticationMiddleware (Sindika)

**Source:** `Sindika.AspNet.Authentication`  
**Purpose:** Validates JWT bearer tokens and populates `HttpContext.User` with claims.

### Behavior

- Checks if the endpoint has `[PublicScope]` attribute → skips authentication
- Reads `Authorization: Bearer {token}` header
- Validates the token using the configured secret key
- Populates `HttpContext.User` with the token's claims
- Returns `401 Unauthorized` if the token is missing, invalid, or expired

---

## 5. AuthorizationMiddleware (Sindika)

**Source:** `Sindika.AspNet.Authentication`  
**Purpose:** Enforces role-based access control (RBAC) based on `[Page]` and `[Event]` attributes.

### Behavior

1. Reads the `[Page]` attribute from the matched controller
2. Reads the `[Event]` attribute from the matched action method
3. Reads the `X-Role-Active` header to identify the user's current role
4. Looks up the role's permissions in Redis cache
5. Checks if the role has access to the specified page + event combination
6. Super admins (`is_super = true` claim) bypass all checks
7. Returns `403 Forbidden` if access is denied

### Cache Structure

Role permissions are cached in Redis to avoid database lookups on every request. The cache is regenerated when:

- The application starts (via `AppSeederService`)
- Roles or profiles are modified
- `ISynchronizeCache.ClearKeys()` and `GenerateRoleKeys()` are called

---

## 6. TransactionOptionMiddleware

**Source:** Custom (`API/Middlewares/TransactionOptionMiddleware.cs`)  
**Purpose:** Reads the `Options.RollbackOnFailure` flag from the request body and configures the `ITransactionOption` service accordingly.

### How It Works

1. Reads the request body (using the buffered stream from `EnabledBufferingMiddleware`)
2. Parses the JSON body to extract `Options.RollbackOnFailure`
3. Sets the `ITransactionOption.ConfirmRollback` flag
4. Resets the request body stream position for downstream processing

```csharp
public class TransactionOptionMiddleware
{
    public async Task InvokeAsync(HttpContext context, ITransactionOption _transactionOption)
    {
        if (context.Request.Body.CanSeek)
        {
            context.Request.Body.Position = 0;
            var reader = new StreamReader(context.Request.Body);
            var body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            if (!string.IsNullOrEmpty(body))
            {
                // Parse Options.RollbackOnFailure from request body
                var requestBody = JsonSerializer.Deserialize<JsonElement>(body);
                if (requestBody.TryGetProperty("Options", out var options))
                {
                    if (options.TryGetProperty("RollbackOnFailure", out var rollback))
                    {
                        _transactionOption.ConfirmRollback = rollback.GetBoolean();
                    }
                }
            }
        }
        await _next(context);
    }
}
```

### Usage in Requests

```json
{
    "Data": { ... },
    "Options": {
        "RollbackOnFailure": true
    }
}
```

When `RollbackOnFailure` is `true`, the UnitOfWork will automatically rollback the transaction if any exception occurs during the request processing.

---

## 7. InputValidationMiddleware (Sindika)

**Source:** `Sindika.AspNet.Validation`  
**Purpose:** Validates incoming request data against validation attributes before the request reaches the controller.

### Behavior

- Reads the request body and validates it against the model's validation attributes (`[Mandatory]`, `[MaxLength]`, `[SnakeCase]`, etc.)
- Returns `400 Bad Request` with validation error details if validation fails
- Works in conjunction with `ValidateModelStateFilter` (added to controllers via `builder.Services.AddControllers()` options)

### Configuration

```csharp
builder.Services.Configure<ValidationSettings>(
    builder.Configuration.GetSection("ValidationSettings"));
```

---

## Adding Custom Middleware

To add new middleware:

1. Create a class in `API/Middlewares/`:

```csharp
namespace Sindika.AspNet.{AppCode}.API.Middlewares
{
    public class CustomMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<CustomMiddleware> _logger;

        public CustomMiddleware(RequestDelegate next, ILogger<CustomMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Pre-processing logic
            _logger.LogInformation("Request: {Method} {Path}",
                context.Request.Method, context.Request.Path);

            await _next(context);  // Call next middleware

            // Post-processing logic
            _logger.LogInformation("Response: {StatusCode}",
                context.Response.StatusCode);
        }
    }
}
```

2. Register in `Program.cs` at the appropriate position in the pipeline:

```csharp
app.UseMiddleware<CustomMiddleware>();
```

> **Important:** Consider the execution order carefully. Middleware that reads the request body must come after `EnabledBufferingMiddleware`. Error-handling middleware should be early in the pipeline to catch downstream exceptions.
