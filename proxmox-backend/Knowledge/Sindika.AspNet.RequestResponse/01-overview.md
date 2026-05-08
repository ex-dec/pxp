# Sindika.AspNet.RequestResponse Library

## Overview

**Sindika.AspNet.RequestResponse** is a .NET library that provides standardized request and response structures for ASP.NET Core Web API applications. It simplifies API development by offering reusable, consistent models for handling HTTP requests, responses, errors, and pagination.

### Key Features

- **Standardized Request Models**: Encapsulate headers, data payloads, and behavioral options in a consistent structure
- **Standardized Response Models**: Provide unified response formats with success/error states, metadata, and data payloads
- **Error Handling**: Comprehensive error structures supporting both field-level and form-level validation errors
- **Pagination Support**: Built-in pagination request and response models with filtering and sorting capabilities
- **Helper Utilities**: Static helper methods for quickly creating success and error responses

---

## Package Information

| Property             | Value                            |
| -------------------- | -------------------------------- |
| **Package ID**       | `Sindika.AspNet.RequestResponse` |
| **Version**          | 1.3.1                            |
| **Target Framework** | .NET 9.0                         |
| **License**          | MIT                              |
| **Author**           | Willy Achmat Fauzi               |
| **Company**          | PT Sinergi Dimensi Informatika   |

---

## Installation

Add the library to your project via NuGet:

```bash
dotnet add package Sindika.AspNet.RequestResponse
```

Or via Package Manager Console:

```powershell
Install-Package Sindika.AspNet.RequestResponse
```

---

## Namespaces

The library exposes two primary namespaces:

| Namespace                 | Purpose                              |
| ------------------------- | ------------------------------------ |
| `Sindika.AspNet.Request`  | Contains all request-related models  |
| `Sindika.AspNet.Response` | Contains all response-related models |

---

## Quick Start

### Basic Request/Response Pattern

```csharp
using Sindika.AspNet.Request;
using Sindika.AspNet.Response;

// Define your data model
public class CreateUserDto
{
    public string Name { get; set; }
    public string Email { get; set; }
}

// Controller action receiving a request
[HttpPost]
public IActionResult CreateUser([FromBody] BaseRequest<CreateUserDto> request)
{
    // Access the data payload
    var userData = request.Data;

    // Check request options
    if (request.Options.RollbackOnFailure)
    {
        // Handle transaction rollback logic
    }

    // Create success response
    var response = ResponseHelper.Success<CreateUserDto>(
        data: userData,
        message: "User created successfully"
    );

    return Ok(response);
}
```

### Success Response

```csharp
var response = ResponseHelper.Success<object?, object, MyRequestData>(
    data: createdUser,
    code: "SUC-USR-001",
    message: "User created successfully",
    info: new InfoResponse
    {
        TransactionId = Guid.NewGuid().ToString(),
        Timestamp = DateTime.UtcNow.ToString("o"),
        OperationType = "Create"
    }
);
```

### Error Response

```csharp
var response = ResponseHelper.Error<object?, object>(
    data: null,
    code: "ERR-VAL-001",
    message: "Validation failed",
    errors: new List<ErrorResponse<object>>
    {
        new ErrorResponse<object>
        {
            ErrorDetails = new ErrorDetailResponse
            {
                FieldErrors = new List<FieldErrorResponse>
                {
                    new FieldErrorResponse
                    {
                        Field = "Email",
                        Code = "ERR-VAL-002",
                        Message = "Email format is invalid"
                    }
                }
            }
        }
    }
);
```

---

## Dependencies

This library has a dependency on:

- `Sindika.AspNet.Validation` (v1.0.0)

---

## Documentation Index

| Document                                                 | Description                          |
| -------------------------------------------------------- | ------------------------------------ |
| [02-request-models.md](./02-request-models.md)           | Request model classes documentation  |
| [03-pagination-query.md](./03-pagination-query.md)       | Pagination and query documentation   |
| [04-response-models.md](./04-response-models.md)         | Response model classes documentation |
| [05-error-handling.md](./05-error-handling.md)           | Error handling and validation        |
| [06-pagination-response.md](./06-pagination-response.md) | Pagination response structures       |
| [07-utilities.md](./07-utilities.md)                     | Helper utilities and tools           |
| [08-api-reference.md](./08-api-reference.md)             | Complete API reference               |
