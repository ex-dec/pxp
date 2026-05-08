# Error Handling

## Introduction

The boilerplate uses a centralized error handling strategy through the `GlobalExceptionMiddleware`. All exceptions thrown by controllers, services, or other middleware are caught, mapped to appropriate HTTP status codes, and returned as standardized error responses. The exception types from `Sindika.AspNet.Exception` provide semantic meaning to errors.

---

## Exception Hierarchy

The `Sindika.AspNet.Exception` library provides typed exceptions:

```
Exception
├── UnauthorizedAccessAttemptException    → 401
├── UnauthorizedApiKeyException          → 401
├── ForbiddenAccessException             → 403
├── NotFoundException                     → 404
├── BadRequestException                   → 400
└── InternalServerErrorException          → 500
```

---

## Exception Usage

### NotFoundException

Throw when a requested resource does not exist:

```csharp
using Sindika.AspNet.Exceptions.NotFound;

var entity = await _repository.GetAsync(id)
    ?? throw new NotFoundException("Entity not found.");
```

### BadRequestException

Throw when the request data is invalid or a business rule is violated:

```csharp
using Sindika.AspNet.Exceptions.BadRequest;

if (param.Quantity < 0)
    throw new BadRequestException("Quantity cannot be negative.");
```

### UnauthorizedAccessAttemptException

Throw when the user is not authenticated or the token is invalid:

```csharp
using Sindika.AspNet.Exceptions.Unauthorized;

var userId = User.FindFirst("user_id")?.Value.Adapt<Guid>()
    ?? throw new UnauthorizedAccessAttemptException();
```

### ForbiddenAccessException

Throw when the user is authenticated but lacks the required permission:

```csharp
using Sindika.AspNet.Exceptions.Forbidden;

if (!userRoles.Contains("admin"))
    throw new ForbiddenAccessException("Admin access required.");
```

### InternalServerErrorException

Throw for unexpected server-side errors that should return 500:

```csharp
using Sindika.AspNet.Exceptions.InternalServerError;

throw new InternalServerErrorException("Unable to process the request.");
```

---

## GlobalExceptionMiddleware Mapping

| Exception Type                       | HTTP Status | Error Code                    |
| ------------------------------------ | ----------- | ----------------------------- |
| `UnauthorizedAccessAttemptException` | 401         | `ERR-001-UNAUTHORIZED`        |
| `UnauthorizedApiKeyException`        | 401         | `ERR-0010-UNAUTHORIZED`       |
| `ForbiddenAccessException`           | 403         | `ERR-002-FORBIDDEN`           |
| `NotFoundException`                  | 404         | `ERR-003-NOTFOUND`            |
| `BadRequestException`                | 400         | `ERR-004-BADREQUEST`          |
| `InternalServerErrorException`       | 500         | `ERR-005-INTERNALSERVERERROR` |
| `TimeoutException`                   | 408         | `ERR-006-TIMEOUT`             |
| `InvalidOperationException`          | 400         | `ERR-007-INVALIDOPERATION`    |
| `ArgumentNullException`              | 400         | `ERR-008-ARGUMENTNULL`        |
| `ArgumentException`                  | 400         | `ERR-009-ARGUMENTEXCEPTION`   |
| `Exception` (catch-all)              | 500         | `ERR-999-UNHANDLED`           |

---

## Error Response Format

All error responses follow this JSON structure:

```json
{
  "success": false,
  "code": "ERR-003-NOTFOUND",
  "message": "Entity not found.",
  "data": null,
  "error": null
}
```

| Field     | Type      | Description                               |
| --------- | --------- | ----------------------------------------- |
| `success` | `bool`    | Always `false` for errors                 |
| `code`    | `string`  | Error code for client-side error handling |
| `message` | `string`  | Human-readable error message              |
| `data`    | `object?` | Always `null` for errors                  |
| `error`   | `object?` | Optional additional error details         |

---

## Error Code Conventions

Error codes follow the pattern:

```
ERR-{NUMBER}-{CATEGORY}
```

| Code                          | Category               |
| ----------------------------- | ---------------------- |
| `ERR-001-UNAUTHORIZED`        | Authentication failure |
| `ERR-002-FORBIDDEN`           | Authorization failure  |
| `ERR-003-NOTFOUND`            | Resource not found     |
| `ERR-004-BADREQUEST`          | Invalid request data   |
| `ERR-005-INTERNALSERVERERROR` | Server error           |
| `ERR-005-BADREQUEST`          | Generic bad request    |
| `ERR-006-TIMEOUT`             | Request timeout        |
| `ERR-007-INVALIDOPERATION`    | Invalid operation      |
| `ERR-008-ARGUMENTNULL`        | Missing argument       |
| `ERR-009-ARGUMENTEXCEPTION`   | Invalid argument       |
| `ERR-0010-UNAUTHORIZED`       | API key failure        |
| `ERR-999-UNHANDLED`           | Unknown error          |

---

## Logging in Error Handling

The middleware logs errors at different levels based on severity:

| HTTP Status | Log Level | Example                                    |
| ----------- | --------- | ------------------------------------------ |
| 400         | `Warning` | Bad request, validation error              |
| 401         | `Warning` | Unauthorized access attempt                |
| 403         | `Warning` | Forbidden access                           |
| 404         | `Warning` | Resource not found                         |
| 408         | `Warning` | Request timeout                            |
| 500         | `Error`   | Internal server error, unhandled exception |

```csharp
catch (NotFoundException ex)
{
    _logger.LogWarning(ex, "Not found: {Message}", ex.Message);
    // ...
}
catch (Exception ex)
{
    _logger.LogError(ex, "Unhandled: {Message}", ex.Message);
    // ...
}
```

---

## Best Practices

1. **Use typed exceptions** — Always throw Sindika exception types instead of generic `Exception`. This ensures proper HTTP status codes and error codes.

2. **Include descriptive messages** — Exception messages are returned to the client. Make them clear and actionable:

   ```csharp
   // Good
   throw new NotFoundException("Product with ID 'abc' not found.");

   // Bad
   throw new NotFoundException("Not found.");
   ```

3. **Never expose sensitive information** — Don't include stack traces, SQL queries, or internal paths in error messages.

4. **Let the middleware handle it** — Don't catch exceptions in controllers unless you need to transform the error. Let them propagate to `GlobalExceptionMiddleware`.

5. **Use null-coalescing throw pattern** — For common not-found scenarios:

   ```csharp
   var entity = await _repository.GetAsync(id)
       ?? throw new NotFoundException($"Entity with ID '{id}' not found.");
   ```

6. **Transaction rollback on errors** — When using explicit transactions, always rollback in the `catch` block:
   ```csharp
   catch (Exception)
   {
       await _unitOfWork.RollbackAsync();
       throw; // Re-throw for GlobalExceptionMiddleware
   }
   ```
