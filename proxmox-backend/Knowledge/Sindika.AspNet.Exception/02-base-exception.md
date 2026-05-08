# BaseException Class

The `BaseException` class is the abstract root of all exceptions in the `Sindika.AspNet.Exception` library. It extends `System.Exception` and provides standardized properties for HTTP-aware error handling.

## Namespace

```csharp
namespace Sindika.AspNet.Exceptions
```

## Class Definition

```csharp
public abstract class BaseException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string Code { get; set; }
    public string Description { get; set; }
    public string CustomMessage { get; }

    protected BaseException(HttpStatusCode statusCode, string code, string description, string message = "");
    protected BaseException(string message = "");
    protected BaseException(HttpStatusCode statusCode, string code, string description, string message, Exception innerException);

    public virtual string GetMessage();
    public virtual string GetCode();
    public virtual string GetUserMessage();
}
```

## Properties

### StatusCode

```csharp
public HttpStatusCode StatusCode { get; }
```

The HTTP status code associated with this exception. This maps directly to `System.Net.HttpStatusCode` enum values.

**Usage Example:**

```csharp
try
{
    // Some operation
}
catch (BaseException ex)
{
    Response.StatusCode = (int)ex.StatusCode; // e.g., 400, 401, 404, 500
}
```

### Code

```csharp
public string Code { get; set; }
```

A standardized error code following the format `ERR-{CATEGORY}-{NUMBER}`. This code is intended for programmatic error handling and logging.

**Format Examples:**

- `ERR-AUTH-001` - Authentication failed
- `ERR-INP-001` - Malformed JSON input
- `ERR-DB-004` - Unique constraint violation

### Description

```csharp
public string Description { get; set; }
```

A technical description of the error. This is typically used for developer debugging and logging purposes.

**Example:**

```csharp
// Description: "Invalid input: Expected a JSON object, but received malformed JSON."
```

### CustomMessage

```csharp
public string CustomMessage { get; }
```

An optional custom message provided when throwing the exception. This allows for context-specific information.

**Example:**

```csharp
throw new NotFoundException("ERR-RES-404", $"User with ID {userId} not found");
// CustomMessage will contain: "User with ID 123 not found"
```

## Constructors

### Primary Constructor

```csharp
protected BaseException(HttpStatusCode statusCode, string code, string description, string message = "")
```

Creates an exception with full HTTP context.

**Parameters:**

- `statusCode`: The HTTP status code for this error
- `code`: The standardized error code (e.g., `ERR-AUTH-001`)
- `description`: Technical description of the error
- `message`: Optional custom message for context-specific details

**Example:**

```csharp
public class CustomException : BaseException
{
    public CustomException(string details)
        : base(HttpStatusCode.BadRequest, "ERR-CUSTOM-001", "Custom error occurred", details)
    {
    }
}
```

### Simple Constructor

```csharp
protected BaseException(string message = "")
```

Creates an exception with minimal information. Sets `Code` and `Description` to empty strings.

### Constructor with Inner Exception

```csharp
protected BaseException(HttpStatusCode statusCode, string code, string description, string message, Exception innerException)
```

Creates an exception wrapping another exception, useful for exception chaining.

**Example:**

```csharp
try
{
    await _database.ExecuteAsync(query);
}
catch (SqlException ex)
{
    throw new DatabaseException(
        HttpStatusCode.InternalServerError,
        "ERR-DB-001",
        "Database operation failed",
        "Failed to execute query",
        ex  // Original exception preserved
    );
}
```

## Methods

### GetMessage()

```csharp
public virtual string GetMessage()
```

Returns a formatted message combining the code, description, and custom message.

**Return Format:** `"{Code}: {Description} ({CustomMessage})"`

**Example:**

```csharp
var ex = new NotFoundException("User not found");
Console.WriteLine(ex.GetMessage());
// Output: "ERR-RES-404: Resource not found (User not found)"
```

### GetCode()

```csharp
public virtual string GetCode()
```

Returns the error code. Can be overridden by derived classes to provide different behavior.

**Example:**

```csharp
var ex = new AccessTokenExpiredException();
Console.WriteLine(ex.GetCode());
// Output: "ERR-AUTH-003"
```

### GetUserMessage()

```csharp
public virtual string GetUserMessage()
```

Returns a user-friendly message. If `CustomMessage` is provided, returns that; otherwise returns the `Description`.

**Logic:**

```csharp
return !string.IsNullOrWhiteSpace(CustomMessage) ? CustomMessage : Description;
```

**Example:**

```csharp
// With custom message
var ex1 = new NotFoundException("User John not found");
Console.WriteLine(ex1.GetUserMessage());
// Output: "User John not found"

// Without custom message
var ex2 = new AccessTokenExpiredException();
Console.WriteLine(ex2.GetUserMessage());
// Output: "Your session has expired. Please log in again."
```

## Usage in Exception Handlers

### ASP.NET Core Middleware

```csharp
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BaseException ex)
        {
            _logger.LogWarning(ex, "Application exception: {Code} - {Description}",
                ex.Code, ex.Description);

            context.Response.StatusCode = (int)ex.StatusCode;
            context.Response.ContentType = "application/json";

            var response = new
            {
                success = false,
                error = new
                {
                    code = ex.GetCode(),
                    message = ex.GetUserMessage()
                }
            };

            await context.Response.WriteAsJsonAsync(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");

            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                error = new
                {
                    code = "ERR-SRV-500",
                    message = "An internal server error occurred. Please try again later."
                }
            });
        }
    }
}
```

### IExceptionHandler Implementation (.NET 8+)

```csharp
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is BaseException baseException)
        {
            _logger.LogWarning(
                "Handled exception: {StatusCode} {Code} - {Message}",
                baseException.StatusCode,
                baseException.Code,
                baseException.Description);

            httpContext.Response.StatusCode = (int)baseException.StatusCode;

            await httpContext.Response.WriteAsJsonAsync(new
            {
                code = baseException.GetCode(),
                message = baseException.GetUserMessage(),
                timestamp = DateTime.UtcNow
            }, cancellationToken);

            return true;
        }

        return false;
    }
}
```

## Creating Custom Exceptions

### Basic Custom Exception

```csharp
using System.Net;
using Sindika.AspNet.Exceptions;

namespace MyApp.Exceptions
{
    public class OrderNotFoundException : BaseException
    {
        public OrderNotFoundException(Guid orderId)
            : base(HttpStatusCode.NotFound,
                   "ERR-ORD-001",
                   "Order not found",
                   $"Order with ID {orderId} does not exist")
        {
        }
    }
}
```

### Exception with Additional Properties

```csharp
public class ValidationException : BaseException
{
    public List<string> Errors { get; }

    public ValidationException(List<string> errors)
        : base(HttpStatusCode.BadRequest,
               "ERR-VAL-001",
               "Validation failed",
               string.Join("; ", errors))
    {
        Errors = errors;
    }
}
```

### Overriding Virtual Methods

```csharp
public class SecureInternalException : BaseException
{
    public SecureInternalException(string internalDetails)
        : base(HttpStatusCode.InternalServerError,
               "ERR-SEC-001",
               internalDetails,  // Stored for logging
               "")
    {
    }

    // Override to never expose internal details to users
    public override string GetUserMessage()
    {
        return "An error occurred. Please contact support.";
    }

    // Override to return generic code for security
    public override string GetCode()
    {
        return "ERR-SRV-500";
    }
}
```

## Best Practices

1. **Always catch `BaseException` separately from generic `Exception`** to provide appropriate HTTP responses.

2. **Use `GetUserMessage()` for API responses** - it automatically handles the logic of showing custom or default messages.

3. **Log with `GetMessage()`** - it provides full context including code, description, and custom message.

4. **Prefer specific exception types** over generic ones for better error categorization.

5. **Include context in custom messages** - make debugging easier by including relevant IDs or parameters.

```csharp
// Good: Includes context
throw new NotFoundException($"Product with SKU '{sku}' not found in catalog '{catalogId}'");

// Less helpful: Generic message
throw new NotFoundException("Product not found");
```
