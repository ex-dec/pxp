# Bad Request Exceptions (HTTP 400)

Bad Request exceptions indicate that the server cannot process the request due to client-side errors such as malformed syntax, invalid input, or missing required fields.

## Namespace

```csharp
using Sindika.AspNet.Exceptions.BadRequest;
using Sindika.AspNet.Exceptions.BadRequest.InputFormatError;
using Sindika.AspNet.Exceptions.BadRequest.StructureFormatError;
```

---

## BadRequestException (Base Class)

The base class for all 400 Bad Request exceptions.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest
{
    public class BadRequestException : BaseException
    {
        public BadRequestException(string code, string message)
            : base(HttpStatusCode.BadRequest, code, message)
        {
        }

        public BadRequestException()
            : base(HttpStatusCode.BadRequest, "", "")
        {
        }
    }
}
```

### Usage

```csharp
// For custom bad request scenarios not covered by specific exceptions
throw new BadRequestException("ERR-CUSTOM-001", "Custom validation error message");
```

---

## Input Format Error Exceptions

These exceptions handle issues with the format or type of input data received.

### EmptyPayloadException

Thrown when the request body is empty but content was expected.

| Property        | Value                                                                            |
| --------------- | -------------------------------------------------------------------------------- |
| **Error Code**  | `ERR-INP-004`                                                                    |
| **Message**     | Invalid input: Expected a non-empty payload, but received an empty request body. |
| **HTTP Status** | 400 Bad Request                                                                  |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.InputFormatError
{
    public class EmptyPayloadException : BadRequestException
    {
        public EmptyPayloadException()
            : base("ERR-INP-004",
                   "Invalid input: Expected a non-empty payload, but received an empty request body.")
        {
        }
    }
}
```

**When to Use:**

```csharp
public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
{
    if (request == null)
    {
        throw new EmptyPayloadException();
    }
    // Process request...
}
```

---

### InvalidInputTypeException

Thrown when the input type doesn't match the expected type.

| Property        | Value                                                            |
| --------------- | ---------------------------------------------------------------- |
| **Error Code**  | `ERR-INP-002`                                                    |
| **Message**     | Invalid input: Expected a string, but received a {receivedType}. |
| **HTTP Status** | 400 Bad Request                                                  |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.InputFormatError
{
    public class InvalidInputTypeException : BadRequestException
    {
        public InvalidInputTypeException(string receivedType)
            : base("ERR-INP-002",
                   $"Invalid input: Expected a string, but received a {receivedType}.")
        {
        }
    }
}
```

**When to Use:**

```csharp
public void ValidateField(object value)
{
    if (value is not string)
    {
        throw new InvalidInputTypeException(value.GetType().Name);
    }
}
```

---

### MalformedJsonException

Thrown when the JSON payload cannot be parsed.

| Property        | Value                                                               |
| --------------- | ------------------------------------------------------------------- |
| **Error Code**  | `ERR-INP-001`                                                       |
| **Message**     | Invalid input: Expected a JSON object, but received malformed JSON. |
| **HTTP Status** | 400 Bad Request                                                     |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.InputFormatError
{
    public class MalformedJsonException : BadRequestException
    {
        public MalformedJsonException()
            : base("ERR-INP-001",
                   "Invalid input: Expected a JSON object, but received malformed JSON.")
        {
        }
    }
}
```

**When to Use:**

```csharp
try
{
    var data = JsonSerializer.Deserialize<MyDto>(jsonString);
}
catch (JsonException)
{
    throw new MalformedJsonException();
}
```

---

### UnexpectedPayloadException

Thrown when the payload contains unexpected content.

| Property        | Value                       |
| --------------- | --------------------------- |
| **Error Code**  | `ERR-INP-005`               |
| **Message**     | Unexpected payload received |
| **HTTP Status** | 400 Bad Request             |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.InputFormatError
{
    public class UnexpectedPayloadException : BadRequestException
    {
        public UnexpectedPayloadException()
            : base("ERR-INP-005", "Unexpected payload received")
        {
        }
    }
}
```

---

### UnsupportedContentTypeException

Thrown when the Content-Type header specifies an unsupported media type.

| Property        | Value                                                                             |
| --------------- | --------------------------------------------------------------------------------- |
| **Error Code**  | `ERR-INP-003`                                                                     |
| **Message**     | Unsupported content type: Expected application/json, but received {receivedType}. |
| **HTTP Status** | 400 Bad Request                                                                   |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.InputFormatError
{
    public class UnsupportedContentTypeException : BadRequestException
    {
        public UnsupportedContentTypeException(string receivedType)
            : base("ERR-INP-003",
                   $"Unsupported content type: Expected application/json, but received {receivedType}.")
        {
        }
    }
}
```

**When to Use:**

```csharp
public async Task ValidateContentType(HttpContext context)
{
    var contentType = context.Request.ContentType;
    if (!contentType?.Contains("application/json") ?? true)
    {
        throw new UnsupportedContentTypeException(contentType ?? "none");
    }
}
```

---

## Structure Format Error Exceptions

These exceptions handle issues with the structure of the data payload.

### InvalidArrayStructureException

Thrown when an array field has an invalid structure.

| Property        | Value                                             |
| --------------- | ------------------------------------------------- |
| **Error Code**  | `ERR-STF-002`                                     |
| **Message**     | Invalid structure: The array structure is invalid |
| **HTTP Status** | 400 Bad Request                                   |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.StructureFormatError
{
    public class InvalidArrayStructureException : BadRequestException
    {
        public InvalidArrayStructureException()
            : base("ERR-STF-002",
                   "Invalid structure: The array structure is invalid")
        {
        }
    }
}
```

---

### InvalidDataStructureException

Thrown when the overall data structure doesn't match expectations.

| Property        | Value                                                                       |
| --------------- | --------------------------------------------------------------------------- |
| **Error Code**  | `ERR-STF-001`                                                               |
| **Message**     | Invalid structure: The data provided does not match the expected structure. |
| **HTTP Status** | 400 Bad Request                                                             |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.StructureFormatError
{
    public class InvalidDataStructureException : BadRequestException
    {
        public InvalidDataStructureException()
            : base("ERR-STF-001",
                   "Invalid structure: The data provided does not match the expected structure.")
        {
        }
    }
}
```

**When to Use:**

```csharp
public void ValidateStructure(JsonDocument doc)
{
    if (doc.RootElement.ValueKind != JsonValueKind.Object)
    {
        throw new InvalidDataStructureException();
    }
}
```

---

### MissingNestedObjectException

Thrown when a required nested object is missing from the payload.

| Property        | Value                                                  |
| --------------- | ------------------------------------------------------ |
| **Error Code**  | `ERR-STF-004`                                          |
| **Message**     | Invalid structure: A required nested object is missing |
| **HTTP Status** | 400 Bad Request                                        |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.StructureFormatError
{
    public class MissingNestedObjectException : BadRequestException
    {
        public MissingNestedObjectException()
            : base("ERR-STF-004",
                   "Invalid structure: A required nested object is missing")
        {
        }
    }
}
```

---

### MissingRequiredFieldException

Thrown when a required field is missing from the request payload.

| Property        | Value                                                                                  |
| --------------- | -------------------------------------------------------------------------------------- |
| **Error Code**  | `ERR-STF-003`                                                                          |
| **Message**     | Invalid structure: The required field {fieldName} is missing from the request payload. |
| **HTTP Status** | 400 Bad Request                                                                        |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.StructureFormatError
{
    public class MissingRequiredFieldException : BadRequestException
    {
        public MissingRequiredFieldException(string fieldName)
            : base("ERR-STF-003",
                   $"Invalid structure: The required field {fieldName} is missing from the request payload.")
        {
        }
    }
}
```

**When to Use:**

```csharp
public void ValidateRequest(CreateUserRequest request)
{
    if (string.IsNullOrEmpty(request.Email))
    {
        throw new MissingRequiredFieldException("email");
    }

    if (string.IsNullOrEmpty(request.Password))
    {
        throw new MissingRequiredFieldException("password");
    }
}
```

---

### UnexpectedFieldException

Thrown when the payload contains fields that are not expected.

| Property        | Value                                                |
| --------------- | ---------------------------------------------------- |
| **Error Code**  | `ERR-STF-005`                                        |
| **Message**     | Invalid structure: Unexpected field found in payload |
| **HTTP Status** | 400 Bad Request                                      |

```csharp
namespace Sindika.AspNet.Exceptions.BadRequest.StructureFormatError
{
    public class UnexpectedFieldException : BadRequestException
    {
        public UnexpectedFieldException()
            : base("ERR-STF-005",
                   "Invalid structure: Unexpected field found in payload")
        {
        }
    }
}
```

---

## Error Code Summary

| Error Code    | Exception Class                   | Description                 |
| ------------- | --------------------------------- | --------------------------- |
| `ERR-INP-001` | `MalformedJsonException`          | Malformed JSON input        |
| `ERR-INP-002` | `InvalidInputTypeException`       | Wrong input type            |
| `ERR-INP-003` | `UnsupportedContentTypeException` | Wrong Content-Type          |
| `ERR-INP-004` | `EmptyPayloadException`           | Empty request body          |
| `ERR-INP-005` | `UnexpectedPayloadException`      | Unexpected payload content  |
| `ERR-STF-001` | `InvalidDataStructureException`   | Invalid data structure      |
| `ERR-STF-002` | `InvalidArrayStructureException`  | Invalid array structure     |
| `ERR-STF-003` | `MissingRequiredFieldException`   | Missing required field      |
| `ERR-STF-004` | `MissingNestedObjectException`    | Missing nested object       |
| `ERR-STF-005` | `UnexpectedFieldException`        | Unexpected field in payload |

---

## Practical Examples

### Request Validation Service

```csharp
using Sindika.AspNet.Exceptions.BadRequest.InputFormatError;
using Sindika.AspNet.Exceptions.BadRequest.StructureFormatError;

public class RequestValidationService
{
    public void ValidateCreateUserRequest(CreateUserRequest? request)
    {
        if (request == null)
        {
            throw new EmptyPayloadException();
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new MissingRequiredFieldException("email");
        }

        if (string.IsNullOrWhiteSpace(request.FirstName))
        {
            throw new MissingRequiredFieldException("firstName");
        }

        if (request.Address == null)
        {
            throw new MissingNestedObjectException();
        }
    }

    public void ValidateJsonPayload(string? jsonContent, string? contentType)
    {
        if (string.IsNullOrEmpty(contentType) || !contentType.Contains("application/json"))
        {
            throw new UnsupportedContentTypeException(contentType ?? "none");
        }

        if (string.IsNullOrWhiteSpace(jsonContent))
        {
            throw new EmptyPayloadException();
        }

        try
        {
            JsonDocument.Parse(jsonContent);
        }
        catch (JsonException)
        {
            throw new MalformedJsonException();
        }
    }
}
```

### API Controller Usage

```csharp
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly RequestValidationService _validator;
    private readonly IUserService _userService;

    public UsersController(RequestValidationService validator, IUserService userService)
    {
        _validator = validator;
        _userService = userService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
    {
        _validator.ValidateCreateUserRequest(request);

        var user = await _userService.CreateAsync(request);
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
    }
}
```
