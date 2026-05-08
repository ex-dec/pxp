# Sindika.AspNet.Exception Library

A comprehensive exception handling library for ASP.NET Core backend applications. This library provides structured, HTTP-aware exceptions with standardized error codes and user-friendly messages.

## Overview

`Sindika.AspNet.Exception` provides a hierarchical exception system that maps directly to HTTP status codes, enabling consistent error handling across your ASP.NET Core applications.

### Key Features

- **HTTP Status Code Mapping**: Each exception category corresponds to a specific HTTP status code
- **Standardized Error Codes**: Consistent `ERR-XXX-NNN` format for programmatic error handling
- **User-Friendly Messages**: Pre-configured messages suitable for end-user display
- **PostgreSQL Integration**: Built-in mapping for 60+ PostgreSQL error codes
- **Application-Level Customization**: JSON-based error dictionary for custom business errors

## Installation

Add the package reference to your project:

```xml
<PackageReference Include="Sindika.AspNet.Exception" Version="1.0.0" />
```

Or via NuGet Package Manager:

```bash
dotnet add package Sindika.AspNet.Exception
```

## Quick Start

### Basic Exception Handling

```csharp
using Sindika.AspNet.Exceptions.NotFound;
using Sindika.AspNet.Exceptions.BadRequest;
using Sindika.AspNet.Exceptions.Unauthorized;

// Throw when a resource is not found
public async Task<User> GetUserAsync(int id)
{
    var user = await _repository.FindByIdAsync(id);
    if (user == null)
    {
        throw new NotFoundException($"User with ID {id} not found");
    }
    return user;
}

// Throw for validation errors
public void ValidateInput(CreateUserRequest request)
{
    if (string.IsNullOrEmpty(request.Email))
    {
        throw new MissingRequiredFieldException("email");
    }
}

// Throw for authentication failures
public void ValidateToken(string token)
{
    if (IsTokenExpired(token))
    {
        throw new AccessTokenExpiredException();
    }
}
```

### Global Exception Handler

```csharp
using Sindika.AspNet.Exceptions;

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is BaseException baseException)
        {
            httpContext.Response.StatusCode = (int)baseException.StatusCode;

            await httpContext.Response.WriteAsJsonAsync(new
            {
                code = baseException.GetCode(),
                message = baseException.GetUserMessage(),
                description = baseException.Description
            }, cancellationToken);

            return true;
        }

        return false;
    }
}
```

## Architecture

```
BaseException (abstract)
├── BadRequestException (400)
│   ├── InputFormatError/
│   │   ├── EmptyPayloadException
│   │   ├── InvalidInputTypeException
│   │   ├── MalformedJsonException
│   │   ├── UnexpectedPayloadException
│   │   └── UnsupportedContentTypeException
│   ├── StructureFormatError/
│   │   ├── InvalidArrayStructureException
│   │   ├── InvalidDataStructureException
│   │   ├── MissingNestedObjectException
│   │   ├── MissingRequiredFieldException
│   │   └── UnexpectedFieldException
│   └── Application/
│       ├── ApplicationLevelException
│       └── ApplicationLevelExceptionUnsafe
├── UnauthorizedException (401)
│   ├── AccessTokenExpiredException
│   ├── AccessTokenInvalidException
│   ├── AuthenticationFailedException
│   ├── InvalidCredentialException
│   ├── TokenNotProvidedException
│   └── ... (20 total)
├── ForbiddenException (403)
│   ├── ApplicationAccessDeniedException
│   └── RoleBasedAccessDeniedException
├── NotFoundException (404)
├── MethodNotAllowedException (405)
├── TooManyRequestsException (429)
│   ├── RateLimitExceededException
│   ├── RateLimitExceededEndpointException
│   ├── RateLimitExceededIPException
│   ├── RateLimitExceededUserException
│   └── BurstRateLimitExceededException
└── InternalServerErrorException (500)
    ├── Cache/
    │   └── FailedConnectCacheException
    ├── Config/
    │   ├── InvalidConfigurationException
    │   └── MissingConfigurationException
    ├── Database/
    │   ├── FailedConnectDatabaseException
    │   ├── QuerySyntaxErrorException
    │   └── Postgresql/
    │       ├── PostgresErrorException
    │       └── PostgresErrorMapping
    └── General/
        └── InvalidArgumentException
```

## Error Code Format

All error codes follow the pattern: `ERR-{CATEGORY}-{NUMBER}`

| Prefix     | Category                | HTTP Status |
| ---------- | ----------------------- | ----------- |
| `ERR-INP`  | Input Format Errors     | 400         |
| `ERR-STF`  | Structure Format Errors | 400         |
| `ERR-AUTH` | Authentication Errors   | 401         |
| `ERR-FORB` | Forbidden Errors        | 403         |
| `ERR-RES`  | Resource Errors         | 404         |
| `ERR-RATE` | Rate Limiting Errors    | 429         |
| `ERR-SRV`  | Server Errors           | 500         |
| `ERR-DB`   | Database Errors         | 500         |
| `ERR-CACH` | Cache Errors            | 500         |
| `ERR-CONF` | Configuration Errors    | 500         |
| `ERR-GEN`  | General Errors          | 500         |

## Documentation Index

1. [Overview](01-overview.md) - This document
2. [BaseException](02-base-exception.md) - Core exception class
3. [Bad Request Exceptions](03-bad-request-exceptions.md) - 400 errors
4. [Unauthorized Exceptions](04-unauthorized-exceptions.md) - 401 errors
5. [Forbidden Exceptions](05-forbidden-exceptions.md) - 403 errors
6. [Not Found Exceptions](06-not-found-exceptions.md) - 404 errors
7. [Method Not Allowed](07-method-not-allowed-exceptions.md) - 405 errors
8. [Too Many Requests](08-too-many-requests-exceptions.md) - 429 errors
9. [Internal Server Error](09-internal-server-error-exceptions.md) - 500 errors
10. [Application Level](10-application-level-exceptions.md) - Custom business errors
11. [PostgreSQL Handling](11-postgresql-error-handling.md) - Database error mapping
12. [Error Codes Reference](12-error-codes-reference.md) - Complete reference

## Namespace Structure

```csharp
Sindika.AspNet.Exceptions                                    // BaseException
Sindika.AspNet.Exceptions.BadRequest                         // BadRequestException
Sindika.AspNet.Exceptions.BadRequest.InputFormatError        // Input validation exceptions
Sindika.AspNet.Exceptions.BadRequest.StructureFormatError    // Structure validation exceptions
Sindika.AspNet.Exceptions.Application                        // ApplicationLevelException
Sindika.AspNet.Exceptions.Unauthorized                       // Authentication exceptions
Sindika.AspNet.Exceptions.Forbidden                          // Authorization exceptions
Sindika.AspNet.Exceptions.NotFound                           // Resource not found exceptions
Sindika.AspNet.Exceptions.MethodNotAllowed                   // Method not allowed exceptions
Sindika.AspNet.Exceptions.TooManyRequests                    // Rate limiting exceptions
Sindika.AspNet.Exceptions.InternalServerError                // Server error exceptions
Sindika.AspNet.Exceptions.InternalServerError.Database       // Database exceptions
Sindika.AspNet.Exceptions.InternalServerError.Database.Postgresql // PostgreSQL exceptions
```

## License

MIT License - Copyright © PT Sinergi Dimensi Informatika 2025
