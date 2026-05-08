# Response Models

This document provides comprehensive documentation for response model classes in the `Sindika.AspNet.Response` namespace.

---

## BaseResponse\<T, Y\>

The primary response wrapper that provides a standardized structure for all API responses.

### Namespace

```csharp
Sindika.AspNet.Response
```

### Definition

```csharp
public class BaseResponse<T, Y>
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("info")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InfoResponse? Info { get; set; }

    [JsonPropertyName("data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public T? Data { get; set; }

    [JsonPropertyName("error")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ErrorResponse<Y>>? Errors { get; set; }
}
```

### Type Parameters

| Parameter | Description                                                                  |
| --------- | ---------------------------------------------------------------------------- |
| `T`       | The type of the data payload                                                 |
| `Y`       | The type of error data (typically `object` or a specific error context type) |

### Properties

| Property  | Type                      | JSON Name | Nullable | Description                                                                      |
| --------- | ------------------------- | --------- | -------- | -------------------------------------------------------------------------------- |
| `Success` | `bool`                    | `success` | No       | Indicates whether the operation was successful                                   |
| `Code`    | `string`                  | `code`    | No       | A unique code identifying the response type (e.g., `SUC-USR-001`, `ERR-VAL-002`) |
| `Message` | `string`                  | `message` | No       | Human-readable message describing the result                                     |
| `Info`    | `InfoResponse?`           | `info`    | Yes      | Optional operation metadata (omitted from JSON when null)                        |
| `Data`    | `T?`                      | `data`    | Yes      | The response data payload (omitted from JSON when null)                          |
| `Errors`  | `List<ErrorResponse<Y>>?` | `error`   | Yes      | List of errors when operation fails (omitted from JSON when null)                |

### JSON Serialization Behavior

Properties marked with `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` are excluded from the JSON output when their value is `null`. This keeps responses clean and reduces payload size.

### Success Response JSON Structure

```json
{
  "success": true,
  "code": "SUC-USR-001",
  "message": "User created successfully",
  "info": {
    "transactionId": "550e8400-e29b-41d4-a716-446655440000",
    "timestamp": "2025-02-09T14:30:00.000Z",
    "operationType": "Create",
    "recordCount": 1
  },
  "data": {
    "id": 123,
    "name": "John Doe",
    "email": "john@example.com"
  }
}
```

### Error Response JSON Structure

```json
{
  "success": false,
  "code": "ERR-VAL-001",
  "message": "Validation failed",
  "error": [
    {
      "data": null,
      "errorDetails": {
        "formErrors": [],
        "fieldErrors": [
          {
            "field": "email",
            "code": "ERR-INPT-007",
            "message": "Invalid email format"
          }
        ]
      }
    }
  ]
}
```

### Usage Examples

#### Creating a Success Response

```csharp
public IActionResult GetUser(int id)
{
    var user = _userService.GetById(id);

    var response = new BaseResponse<UserDto, object?>
    {
        Success = true,
        Code = "SUC-USR-001",
        Message = "User retrieved successfully",
        Data = new UserDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email
        },
        Info = new InfoResponse
        {
            TransactionId = Guid.NewGuid().ToString(),
            Timestamp = DateTime.UtcNow.ToString("o"),
            OperationType = "Read"
        }
    };

    return Ok(response);
}
```

#### Creating an Error Response

```csharp
public IActionResult CreateUser([FromBody] CreateUserRequest request)
{
    if (!ModelState.IsValid)
    {
        var response = new BaseResponse<object?, object>
        {
            Success = false,
            Code = "ERR-VAL-001",
            Message = "Validation failed",
            Errors = new List<ErrorResponse<object>>
            {
                new ErrorResponse<object>
                {
                    ErrorDetails = new ErrorDetailResponse
                    {
                        FieldErrors = ModelState
                            .Where(x => x.Value.Errors.Any())
                            .SelectMany(x => x.Value.Errors.Select(e => new FieldErrorResponse
                            {
                                Field = x.Key,
                                Code = "ERR-VAL-002",
                                Message = e.ErrorMessage
                            }))
                            .ToList()
                    }
                }
            }
        };

        return BadRequest(response);
    }

    // Process valid request...
}
```

---

## InfoResponse

Contains metadata about the operation, useful for auditing, tracking, and debugging.

### Definition

```csharp
public class InfoResponse
{
    [JsonPropertyName("transactionId")]
    public string TransactionId { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = string.Empty;

    [JsonPropertyName("operationType")]
    public string OperationType { get; set; } = string.Empty;

    [JsonPropertyName("recordIds")]
    public List<string> RecordIds { get; set; } = new List<string>();

    [JsonPropertyName("executedBy")]
    public string ExecutedBy { get; set; } = string.Empty;

    [JsonPropertyName("executedTime")]
    public string ExecutedTime { get; set; } = string.Empty;

    [JsonPropertyName("moduleName")]
    public string ModuleName { get; set; } = string.Empty;

    [JsonPropertyName("recordCount")]
    public int RecordCount { get; set; } = 0;
}
```

### Properties

| Property        | Type           | JSON Name       | Default    | Description                                            |
| --------------- | -------------- | --------------- | ---------- | ------------------------------------------------------ |
| `TransactionId` | `string`       | `transactionId` | `""`       | Unique identifier for the transaction/operation        |
| `Timestamp`     | `string`       | `timestamp`     | `""`       | ISO 8601 formatted timestamp of the operation          |
| `OperationType` | `string`       | `operationType` | `""`       | Type of operation (e.g., Create, Read, Update, Delete) |
| `RecordIds`     | `List<string>` | `recordIds`     | Empty list | List of affected record identifiers                    |
| `ExecutedBy`    | `string`       | `executedBy`    | `""`       | Username or ID of the user who performed the operation |
| `ExecutedTime`  | `string`       | `executedTime`  | `""`       | Execution time/duration information                    |
| `ModuleName`    | `string`       | `moduleName`    | `""`       | Name of the module or service handling the operation   |
| `RecordCount`   | `int`          | `recordCount`   | `0`        | Number of records affected by the operation            |

### JSON Structure

```json
{
  "transactionId": "550e8400-e29b-41d4-a716-446655440000",
  "timestamp": "2025-02-09T14:30:00.000Z",
  "operationType": "BulkUpdate",
  "recordIds": ["1001", "1002", "1003"],
  "executedBy": "admin@example.com",
  "executedTime": "150ms",
  "moduleName": "UserManagement",
  "recordCount": 3
}
```

### Usage Example

```csharp
private InfoResponse CreateInfoResponse(
    string operationType,
    IEnumerable<string> recordIds,
    string moduleName)
{
    return new InfoResponse
    {
        TransactionId = Guid.NewGuid().ToString(),
        Timestamp = DateTime.UtcNow.ToString("o"),
        OperationType = operationType,
        RecordIds = recordIds.ToList(),
        ExecutedBy = _currentUserService.GetUserId(),
        ExecutedTime = DateTime.UtcNow.ToString("o"),
        ModuleName = moduleName,
        RecordCount = recordIds.Count()
    };
}

// Usage
var info = CreateInfoResponse("Create", new[] { "1001" }, "OrderService");
```

---

## ItemCountResponse\<T\>

A simple response wrapper for returning a count along with a list of items. Useful for list endpoints that need to return total count information.

### Definition

```csharp
public class ItemCountResponse<T>
{
    public long Count { get; set; }

    public List<T> Items { get; set; } = new List<T>();
}
```

### Properties

| Property | Type      | Default    | Description                                                               |
| -------- | --------- | ---------- | ------------------------------------------------------------------------- |
| `Count`  | `long`    | `0`        | Total count of items (can exceed items in the list for paginated results) |
| `Items`  | `List<T>` | Empty list | The list of items                                                         |

### Type Parameter

- `T` - The type of items in the list

### JSON Structure

```json
{
  "count": 150,
  "items": [
    { "id": 1, "name": "Item 1" },
    { "id": 2, "name": "Item 2" }
  ]
}
```

### Usage Example

```csharp
[HttpGet("products")]
public async Task<IActionResult> GetProducts(int page = 1, int pageSize = 10)
{
    var totalCount = await _context.Products.CountAsync();

    var items = await _context.Products
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .Select(p => new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Price = p.Price
        })
        .ToListAsync();

    var result = new ItemCountResponse<ProductDto>
    {
        Count = totalCount,  // Total items in database
        Items = items        // Current page items
    };

    return Ok(ResponseHelper.Success<ItemCountResponse<ProductDto>, object, object>(
        data: result,
        code: "SUC-PRD-001",
        message: "Products retrieved successfully"
    ));
}
```

---

## Response Code Conventions

### Success Codes

| Pattern            | Description             | Example                     |
| ------------------ | ----------------------- | --------------------------- |
| `SUC-GEN-XXX`      | General success codes   | `SUC-GEN-001`               |
| `SUC-{MODULE}-XXX` | Module-specific success | `SUC-USR-001` (User module) |

### Error Codes

| Pattern            | Description            | Example        |
| ------------------ | ---------------------- | -------------- |
| `ERR-VAL-XXX`      | Validation errors      | `ERR-VAL-001`  |
| `ERR-INPT-XXX`     | Input errors           | `ERR-INPT-007` |
| `ERR-AUTH-XXX`     | Authentication errors  | `ERR-AUTH-001` |
| `ERR-PERM-XXX`     | Permission errors      | `ERR-PERM-001` |
| `ERR-{MODULE}-XXX` | Module-specific errors | `ERR-USR-001`  |

---

## Best Practices

### 1. Always Use Consistent Response Structure

All API endpoints should return `BaseResponse<T, Y>` to maintain consistency:

```csharp
// Good - Consistent structure
[HttpGet("{id}")]
public async Task<ActionResult<BaseResponse<UserDto, object>>> GetUser(int id)
{
    var user = await _userService.GetByIdAsync(id);
    if (user == null)
    {
        return NotFound(ResponseHelper.Error<UserDto, object>(
            data: null,
            code: "ERR-USR-001",
            message: "User not found"
        ));
    }

    return Ok(ResponseHelper.Success<UserDto, object, object>(
        data: _mapper.Map<UserDto>(user),
        code: "SUC-USR-001",
        message: "User retrieved successfully"
    ));
}
```

### 2. Include InfoResponse for Audit-Critical Operations

```csharp
[HttpPost]
public async Task<IActionResult> CreateOrder([FromBody] BaseRequest<CreateOrderDto> request)
{
    var order = await _orderService.CreateAsync(request.Data);

    InfoResponse info = null;
    if (request.Options.ShowInfo)
    {
        info = new InfoResponse
        {
            TransactionId = Guid.NewGuid().ToString(),
            Timestamp = DateTime.UtcNow.ToString("o"),
            OperationType = "Create",
            RecordIds = new List<string> { order.Id.ToString() },
            ExecutedBy = User.Identity.Name,
            ModuleName = "OrderService",
            RecordCount = 1
        };
    }

    return Ok(ResponseHelper.Success<OrderDto, object, CreateOrderDto>(
        data: _mapper.Map<OrderDto>(order),
        code: "SUC-ORD-001",
        message: "Order created successfully",
        info: info,
        request: request
    ));
}
```
