# Internal Server Error Exceptions (HTTP 500)

Internal Server Error exceptions indicate that the server encountered an unexpected condition that prevented it from fulfilling the request. These exceptions cover database, cache, configuration, and general server errors.

## Namespace

```csharp
using Sindika.AspNet.Exceptions.InternalServerError;
using Sindika.AspNet.Exceptions.InternalServerError.Database;
```

---

## InternalServerErrorException (Base Class)

The base class for all 500 Internal Server Error exceptions.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.InternalServerError
{
    public class InternalServerErrorException : BaseException
    {
        public InternalServerErrorException(string code, string description, string message)
            : base(HttpStatusCode.InternalServerError, code, description, message)
        {
        }

        public InternalServerErrorException(string code, string description)
            : base(HttpStatusCode.InternalServerError, code, description)
        {
        }

        public InternalServerErrorException(string description)
            : base(HttpStatusCode.InternalServerError, "ERR-SRV-500", description)
        {
        }

        public override string GetUserMessage()
        {
            return "An internal server error occurred. Please try again later.";
        }

        public override string GetCode()
        {
            return "ERR-SRV-500";
        }
    }
}
```

### Important Behavior

The `InternalServerErrorException` overrides `GetUserMessage()` to always return a generic message. This prevents exposing internal error details to users while still logging the actual error.

```csharp
var ex = new InternalServerErrorException("Database connection string is invalid");

// For logging (detailed)
Console.WriteLine(ex.Description);  // "Database connection string is invalid"

// For API response (safe)
Console.WriteLine(ex.GetUserMessage());  // "An internal server error occurred. Please try again later."
```

---

## Configuration Exceptions

### MissingConfigurationException

Thrown when a required configuration value is missing or null.

| Property        | Value                         |
| --------------- | ----------------------------- |
| **Error Code**  | `ERR-CONF-001`                |
| **Description** | Missing or null configuration |
| **HTTP Status** | 500 Internal Server Error     |

```csharp
public class MissingConfigurationException : InternalServerErrorException
{
    public MissingConfigurationException(string message)
        : base("ERR-CONF-001", "Missing or null configuration", message)
    {
    }
}
```

**When to Use:**

```csharp
public class AppSettings
{
    private readonly IConfiguration _configuration;

    public string GetRequiredSetting(string key)
    {
        var value = _configuration[key];

        if (string.IsNullOrEmpty(value))
        {
            throw new MissingConfigurationException($"Configuration key '{key}' is required but not set");
        }

        return value;
    }
}
```

---

### InvalidConfigurationException

Thrown when a configuration value has an invalid format.

| Property        | Value                        |
| --------------- | ---------------------------- |
| **Error Code**  | `ERR-CONF-002`               |
| **Description** | Invalid configuration format |
| **HTTP Status** | 500 Internal Server Error    |

```csharp
public class InvalidConfigurationException : InternalServerErrorException
{
    public InvalidConfigurationException(string message)
        : base("ERR-CONF-002", "Invalid configuration format", message)
    {
    }
}
```

**When to Use:**

```csharp
public class ConnectionConfig
{
    public void Validate()
    {
        if (!Uri.TryCreate(ConnectionString, UriKind.Absolute, out _))
        {
            throw new InvalidConfigurationException(
                $"ConnectionString '{ConnectionString}' is not a valid URI");
        }

        if (Timeout < 0)
        {
            throw new InvalidConfigurationException(
                $"Timeout value {Timeout} must be a positive number");
        }
    }
}
```

---

## Cache Exceptions

### FailedConnectCacheException

Thrown when connection to the cache server fails.

| Property        | Value                     |
| --------------- | ------------------------- |
| **Error Code**  | `ERR-CACH-001`            |
| **Description** | Cache connection failed   |
| **HTTP Status** | 500 Internal Server Error |

```csharp
public class FailedConnectCacheException : BaseException
{
    public string Param { get; set; }
    public string Value { get; set; }

    public FailedConnectCacheException(string param, string value)
        : base(HttpStatusCode.InternalServerError, "ERR-CACH-001", "Cache connection failed")
    {
        Param = param;
        Value = value;
    }

    public override string ToString()
    {
        return $"{Code}: {Message} (Status: {StatusCode}, Param: {Param}, Value: {Value})\nStack Trace:\n{StackTrace}";
    }
}
```

**When to Use:**

```csharp
public class RedisCacheService
{
    private readonly IConnectionMultiplexer _redis;

    public RedisCacheService(string connectionString)
    {
        try
        {
            _redis = ConnectionMultiplexer.Connect(connectionString);
        }
        catch (RedisConnectionException ex)
        {
            throw new FailedConnectCacheException("connectionString", connectionString);
        }
    }
}
```

---

## Database Exceptions

### FailedConnectDatabaseException

Thrown when database connection fails.

| Property        | Value                      |
| --------------- | -------------------------- |
| **Error Code**  | `ERR-DB-020`               |
| **Description** | Database connection failed |
| **HTTP Status** | 500 Internal Server Error  |

```csharp
public class FailedConnectDatabaseException : InternalServerErrorException
{
    public FailedConnectDatabaseException(string message)
        : base("ERR-DB-020", "Database connection failed", message)
    {
    }
}
```

**When to Use:**

```csharp
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly AppDbContext _context;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        try
        {
            await _context.Database.CanConnectAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex)
        {
            throw new FailedConnectDatabaseException(ex.Message);
        }
    }
}
```

---

### ConnectionTimeoutException

Thrown when database connection times out.

| Property        | Value                       |
| --------------- | --------------------------- |
| **Error Code**  | `ERR-DB-021`                |
| **Description** | Database connection timeout |
| **HTTP Status** | 500 Internal Server Error   |

---

### DatabaseAuthenticationFailedException

Thrown when database authentication fails.

| Property        | Value                          |
| --------------- | ------------------------------ |
| **Error Code**  | `ERR-DB-006`                   |
| **Description** | Database authentication failed |
| **HTTP Status** | 500 Internal Server Error      |

---

### DatabaseInteractionFailedException

Thrown when a database operation fails.

| Property        | Value                       |
| --------------- | --------------------------- |
| **Error Code**  | `ERR-DB-007`                |
| **Description** | Database interaction failed |
| **HTTP Status** | 500 Internal Server Error   |

---

### QuerySyntaxErrorException

Thrown when there's a syntax error in a database query.

| Property        | Value                       |
| --------------- | --------------------------- |
| **Error Code**  | `ERR-DB-012`                |
| **Description** | Database query syntax error |
| **HTTP Status** | 500 Internal Server Error   |

```csharp
public class QuerySyntaxErrorException : InternalServerErrorException
{
    public QuerySyntaxErrorException()
        : base("ERR-DB-012", "Database query syntax error")
    {
    }

    public QuerySyntaxErrorException(string message)
        : base("ERR-DB-012", "Database query syntax error", message)
    {
    }
}
```

---

## General Exceptions

### InvalidArgumentException

Thrown when an invalid argument is passed to a method.

| Property        | Value                      |
| --------------- | -------------------------- |
| **Error Code**  | `ERR-GEN-001`              |
| **Description** | Invalid Argument Exception |
| **HTTP Status** | 500 Internal Server Error  |

```csharp
public class InvalidArgumentException : InternalServerErrorException
{
    public InvalidArgumentException(string message)
        : base("ERR-GEN-001", "Invalid Argument Exception", message)
    {
    }
}
```

**When to Use:**

```csharp
public class OrderProcessor
{
    public void ProcessOrder(Order order, int quantity)
    {
        if (quantity <= 0)
        {
            throw new InvalidArgumentException($"Quantity must be positive, got: {quantity}");
        }

        if (order.Status != OrderStatus.Pending)
        {
            throw new InvalidArgumentException(
                $"Order must be in Pending status, got: {order.Status}");
        }

        // Process order...
    }
}
```

---

## Error Code Summary

| Error Code     | Exception Class                         | Description                  |
| -------------- | --------------------------------------- | ---------------------------- |
| `ERR-SRV-500`  | `InternalServerErrorException`          | General server error         |
| `ERR-CONF-001` | `MissingConfigurationException`         | Missing configuration        |
| `ERR-CONF-002` | `InvalidConfigurationException`         | Invalid configuration format |
| `ERR-CACH-001` | `FailedConnectCacheException`           | Cache connection failed      |
| `ERR-DB-006`   | `DatabaseAuthenticationFailedException` | Database auth failed         |
| `ERR-DB-007`   | `DatabaseInteractionFailedException`    | Database operation failed    |
| `ERR-DB-012`   | `QuerySyntaxErrorException`             | Query syntax error           |
| `ERR-DB-020`   | `FailedConnectDatabaseException`        | Database connection failed   |
| `ERR-DB-021`   | `ConnectionTimeoutException`            | Database connection timeout  |
| `ERR-GEN-001`  | `InvalidArgumentException`              | Invalid argument             |

---

## Best Practices

### 1. Never Expose Internal Details to Users

```csharp
// The InternalServerErrorException already handles this
var ex = new FailedConnectDatabaseException("Connection string: Server=prod-db;Password=secret123");

// For logging (includes details)
_logger.LogError(ex, "Database connection failed: {Message}", ex.CustomMessage);

// For API response (safe generic message)
var response = new { error = ex.GetUserMessage() };
// Returns: "An internal server error occurred. Please try again later."
```

### 2. Include Context in Logs

```csharp
try
{
    await _database.ExecuteAsync(query);
}
catch (SqlException ex)
{
    _logger.LogError(ex,
        "Database operation failed. Query: {Query}, Parameters: {Parameters}",
        query,
        parameters);

    throw new DatabaseInteractionFailedException("Query execution failed");
}
```

### 3. Wrap External Exceptions

```csharp
public async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation)
{
    try
    {
        return await _retryPolicy.ExecuteAsync(operation);
    }
    catch (RedisConnectionException ex)
    {
        throw new FailedConnectCacheException("redis", ex.Message);
    }
    catch (NpgsqlException ex)
    {
        throw new FailedConnectDatabaseException(ex.Message);
    }
    catch (TimeoutException ex)
    {
        throw new ConnectionTimeoutException(ex.Message);
    }
}
```

### 4. Validate at Application Startup

```csharp
public class StartupValidationService : IHostedService
{
    private readonly IConfiguration _configuration;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        ValidateRequiredConfiguration();
        return Task.CompletedTask;
    }

    private void ValidateRequiredConfiguration()
    {
        var requiredKeys = new[]
        {
            "ConnectionStrings:Database",
            "Jwt:SecretKey",
            "Redis:ConnectionString"
        };

        foreach (var key in requiredKeys)
        {
            var value = _configuration[key];
            if (string.IsNullOrEmpty(value))
            {
                throw new MissingConfigurationException($"Required configuration '{key}' is not set");
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
```

---

## Complete Exception Handler Example

```csharp
using Sindika.AspNet.Exceptions;
using Sindika.AspNet.Exceptions.InternalServerError;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Handle library exceptions
        if (exception is BaseException baseException)
        {
            _logger.LogWarning(exception,
                "Application exception: {Code} - {Description}",
                baseException.Code,
                baseException.Description);

            httpContext.Response.StatusCode = (int)baseException.StatusCode;

            var response = new ErrorResponse
            {
                Code = baseException.GetCode(),
                Message = baseException.GetUserMessage()
            };

            // In development, include more details
            if (_environment.IsDevelopment())
            {
                response.Detail = baseException.Description;
                response.StackTrace = baseException.StackTrace;
            }

            await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);
            return true;
        }

        // Handle unexpected exceptions
        _logger.LogError(exception, "Unhandled exception");

        httpContext.Response.StatusCode = 500;

        var errorResponse = new ErrorResponse
        {
            Code = "ERR-SRV-500",
            Message = "An internal server error occurred. Please try again later."
        };

        if (_environment.IsDevelopment())
        {
            errorResponse.Detail = exception.Message;
            errorResponse.StackTrace = exception.StackTrace;
        }

        await httpContext.Response.WriteAsJsonAsync(errorResponse, cancellationToken);
        return true;
    }
}

public class ErrorResponse
{
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
    public string? Detail { get; set; }
    public string? StackTrace { get; set; }
}
```
