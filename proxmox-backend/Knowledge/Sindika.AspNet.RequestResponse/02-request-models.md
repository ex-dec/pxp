# Request Models

This document provides comprehensive documentation for all request model classes in the `Sindika.AspNet.Request` namespace.

---

## BaseRequest\<T\>

The primary request wrapper that encapsulates headers, data payload, and request options.

### Namespace

```csharp
Sindika.AspNet.Request
```

### Definition

```csharp
public class BaseRequest<T>
{
    [JsonPropertyName("header")]
    public HeaderRequest? Header { get; set; }

    [JsonPropertyName("data")]
    public required T Data { get; set; }

    [JsonPropertyName("options")]
    public OptionRequest Options { get; set; } = new OptionRequest();
}
```

### Properties

| Property  | Type             | JSON Name | Required | Description                                      |
| --------- | ---------------- | --------- | -------- | ------------------------------------------------ |
| `Header`  | `HeaderRequest?` | `header`  | No       | Optional request headers including authorization |
| `Data`    | `T`              | `data`    | **Yes**  | The main data payload of the request             |
| `Options` | `OptionRequest`  | `options` | No       | Request behavior options (defaults provided)     |

### Type Parameter

- `T` - The type of the data payload

### JSON Structure

```json
{
  "header": {
    "Authorization": "Bearer <token>"
  },
  "data": {
    // Your data payload here
  },
  "options": {
    "showError": true,
    "rollbackOnFailure": true,
    "showInfo": false
  }
}
```

### Usage Example

```csharp
// Define your request data type
public class CreateProductRequest
{
    public string Name { get; set; }
    public decimal Price { get; set; }
    public string Category { get; set; }
}

// In your controller
[HttpPost]
public IActionResult CreateProduct([FromBody] BaseRequest<CreateProductRequest> request)
{
    // Access headers
    var token = request.Header?.Authorization;

    // Access the data payload
    var product = request.Data;

    // Check options
    if (request.Options.RollbackOnFailure)
    {
        // Use transaction with rollback
    }

    if (request.Options.ShowError)
    {
        // Include detailed error information in response
    }

    return Ok();
}
```

---

## HeaderRequest

Contains request-specific headers, primarily for authentication purposes.

### Definition

```csharp
public class HeaderRequest
{
    [JsonPropertyName("Authorization")]
    public string? Authorization { get; set; } = string.Empty;
}
```

### Properties

| Property        | Type      | JSON Name       | Default | Description                                     |
| --------------- | --------- | --------------- | ------- | ----------------------------------------------- |
| `Authorization` | `string?` | `Authorization` | `""`    | Authorization header value (e.g., Bearer token) |

### Usage Example

```csharp
var request = new BaseRequest<MyData>
{
    Header = new HeaderRequest
    {
        Authorization = "Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
    },
    Data = new MyData { /* ... */ }
};
```

---

## OptionRequest

Provides behavioral flags that control how the request should be processed.

### Definition

```csharp
public class OptionRequest
{
    [JsonPropertyName("showError")]
    public bool ShowError { get; set; } = true;

    [JsonPropertyName("rollbackOnFailure")]
    public bool RollbackOnFailure { get; set; } = true;

    [JsonPropertyName("showInfo")]
    public bool ShowInfo { get; set; } = false;
}
```

### Properties

| Property            | Type   | JSON Name           | Default | Description                                                            |
| ------------------- | ------ | ------------------- | ------- | ---------------------------------------------------------------------- |
| `ShowError`         | `bool` | `showError`         | `true`  | Whether to include detailed error information in the response          |
| `RollbackOnFailure` | `bool` | `rollbackOnFailure` | `true`  | Whether to rollback database transactions on failure                   |
| `ShowInfo`          | `bool` | `showInfo`          | `false` | Whether to include operation metadata (`InfoResponse`) in the response |

### Behavior Notes

- **ShowError**: When `true`, error responses will include detailed `ErrorResponse` objects with field/form errors
- **RollbackOnFailure**: When `true`, any database operation failure should trigger a transaction rollback
- **ShowInfo**: When `true`, the `InfoResponse` object will be included in success responses; when `false`, the `ResponseHelper.Success` method will set `Info` to `null`

### Usage Example

```csharp
var request = new BaseRequest<UpdateOrderRequest>
{
    Data = new UpdateOrderRequest { /* ... */ },
    Options = new OptionRequest
    {
        ShowError = true,           // Include detailed errors
        RollbackOnFailure = true,   // Use transactional operations
        ShowInfo = true             // Include operation metadata in response
    }
};
```

---

## SingleUpsertRequest\<T\>

A specialized request model for upsert (update or insert) operations that require a key-value structure.

### Definition

```csharp
public class SingleUpsertRequest<T>
{
    [JsonPropertyName("key")]
    public Dictionary<string, object> Key { get; set; } = new();

    [JsonPropertyName("value")]
    public T Value { get; set; } = default!;
}
```

### Properties

| Property | Type                         | JSON Name | Default          | Description                                      |
| -------- | ---------------------------- | --------- | ---------------- | ------------------------------------------------ |
| `Key`    | `Dictionary<string, object>` | `key`     | Empty dictionary | Key-value pairs identifying the record to upsert |
| `Value`  | `T`                          | `value`   | `default!`       | The data to insert or update                     |

### Type Parameter

- `T` - The type of the value being upserted

### JSON Structure

```json
{
  "key": {
    "Id": 123,
    "TenantId": "tenant-001"
  },
  "value": {
    // Your data payload here
  }
}
```

### Usage Example

```csharp
// Define your upsert data type
public class UserProfileData
{
    public string DisplayName { get; set; }
    public string Bio { get; set; }
    public string AvatarUrl { get; set; }
}

// In your controller
[HttpPut("profile")]
public IActionResult UpsertProfile([FromBody] SingleUpsertRequest<UserProfileData> request)
{
    // Extract the identifying key
    var userId = request.Key["UserId"];

    // Get the data to upsert
    var profileData = request.Value;

    // Perform upsert operation
    _repository.Upsert(userId, profileData);

    return Ok();
}
```

### Composite Key Example

```csharp
// For entities with composite primary keys
var upsertRequest = new SingleUpsertRequest<OrderLineData>
{
    Key = new Dictionary<string, object>
    {
        { "OrderId", 1001 },
        { "ProductId", 5001 },
        { "WarehouseId", "WH-001" }
    },
    Value = new OrderLineData
    {
        Quantity = 10,
        UnitPrice = 29.99m
    }
};
```

---

## Best Practices

### 1. Always Define Concrete Data Types

Instead of using `object` or dynamic types, define specific DTO classes for your request data:

```csharp
// Good
public class CreateCustomerRequest
{
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
}

[HttpPost]
public IActionResult CreateCustomer([FromBody] BaseRequest<CreateCustomerRequest> request)
{
    // Strongly typed access
    var email = request.Data.Email;
}
```

### 2. Respect Request Options

Always check and respect the `Options` properties in your service layer:

```csharp
public async Task<BaseResponse<T, object>> ProcessRequest<T>(
    BaseRequest<T> request,
    Func<T, Task<T>> operation)
{
    using var transaction = await _context.Database.BeginTransactionAsync();

    try
    {
        var result = await operation(request.Data);
        await transaction.CommitAsync();

        return ResponseHelper.Success<T, object, T>(
            result,
            "SUC-001",
            "Operation successful",
            request.Options.ShowInfo ? CreateInfoResponse() : null,
            request
        );
    }
    catch (Exception ex)
    {
        if (request.Options.RollbackOnFailure)
        {
            await transaction.RollbackAsync();
        }

        throw;
    }
}
```

### 3. Use Validation

Combine with data annotations or FluentValidation for robust input validation:

```csharp
public class CreateUserData
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }
}
```
