# Utilities

This document provides documentation for utility classes in the `Sindika.AspNet.Response` namespace.

---

## ResponseHelper

A static helper class that simplifies the creation of standardized success and error responses.

### Namespace

```csharp
Sindika.AspNet.Response
```

### Definition

```csharp
public static class ResponseHelper
{
    public static BaseResponse<T, Y?> Success<T, Y, U>(
        T data,
        string code,
        string message,
        InfoResponse? info = null,
        BaseRequest<U>? request = null);

    public static BaseResponse<object?, object?> Success<T>(
        object? data,
        string message,
        InfoResponse? info = null,
        BaseRequest<T>? request = null);

    public static BaseResponse<object?, object?> Success<T>(
        object? data,
        string code,
        string message,
        InfoResponse? info = null,
        BaseRequest<T>? request = null);

    public static BaseResponse<T?, Y> Error<T, Y>(
        T? data,
        string code,
        string message,
        InfoResponse? info = null,
        List<ErrorResponse<Y>>? errors = null);
}
```

---

## Methods

### Success\<T, Y, U\>

Creates a typed success response with full control over all generic parameters.

```csharp
public static BaseResponse<T, Y?> Success<T, Y, U>(
    T data,
    string code,
    string message,
    InfoResponse? info = null,
    BaseRequest<U>? request = null)
```

| Parameter | Type              | Description                                                 |
| --------- | ----------------- | ----------------------------------------------------------- |
| `data`    | `T`               | The response data payload                                   |
| `code`    | `string`          | Success code (e.g., `"SUC-USR-001"`)                        |
| `message` | `string`          | Human-readable success message                              |
| `info`    | `InfoResponse?`   | Optional operation metadata                                 |
| `request` | `BaseRequest<U>?` | Optional original request (used to check `ShowInfo` option) |

**Behavior**: If `request` is provided and `request.Options.ShowInfo` is `false`, the `info` parameter is set to `null`.

#### Usage Example

```csharp
var response = ResponseHelper.Success<UserDto, object, CreateUserRequest>(
    data: new UserDto { Id = 1, Name = "John" },
    code: "SUC-USR-001",
    message: "User created successfully",
    info: new InfoResponse
    {
        TransactionId = Guid.NewGuid().ToString(),
        Timestamp = DateTime.UtcNow.ToString("o"),
        OperationType = "Create"
    },
    request: originalRequest
);
```

---

### Success\<T\> (Simple - without code)

Creates a simplified success response using default success code `"SUC-GEN-001"`.

```csharp
public static BaseResponse<object?, object?> Success<T>(
    object? data,
    string message,
    InfoResponse? info = null,
    BaseRequest<T>? request = null)
```

| Parameter | Type              | Description                    |
| --------- | ----------------- | ------------------------------ |
| `data`    | `object?`         | The response data payload      |
| `message` | `string`          | Human-readable success message |
| `info`    | `InfoResponse?`   | Optional operation metadata    |
| `request` | `BaseRequest<T>?` | Optional original request      |

#### Usage Example

```csharp
var response = ResponseHelper.Success<CreateUserRequest>(
    data: user,
    message: "User created successfully"
);
```

---

### Success\<T\> (with code)

Creates a success response with a custom code.

```csharp
public static BaseResponse<object?, object?> Success<T>(
    object? data,
    string code,
    string message,
    InfoResponse? info = null,
    BaseRequest<T>? request = null)
```

#### Usage Example

```csharp
var response = ResponseHelper.Success<object>(
    data: products,
    code: "SUC-PRD-001",
    message: "Products retrieved successfully"
);
```

---

### Error\<T, Y\>

Creates an error response with optional error details.

```csharp
public static BaseResponse<T?, Y> Error<T, Y>(
    T? data,
    string code,
    string message,
    InfoResponse? info = null,
    List<ErrorResponse<Y>>? errors = null)
```

| Parameter | Type                      | Description                        |
| --------- | ------------------------- | ---------------------------------- |
| `data`    | `T?`                      | Optional data related to the error |
| `code`    | `string`                  | Error code (e.g., `"ERR-VAL-001"`) |
| `message` | `string`                  | Human-readable error message       |
| `info`    | `InfoResponse?`           | Optional operation metadata        |
| `errors`  | `List<ErrorResponse<Y>>?` | List of detailed error information |

#### Usage Example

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
                        Code = "ERR-INPT-001",
                        Message = "Email is required"
                    }
                }
            }
        }
    }
);
```

---

## ApiResponse\<T\>

A simplified response wrapper for basic API responses.

### Definition

```csharp
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}
```

### Properties

| Property  | Type     | Default | Description                               |
| --------- | -------- | ------- | ----------------------------------------- |
| `Success` | `bool`   | `false` | Indicates if the operation was successful |
| `Message` | `string` | `""`    | Human-readable message                    |
| `Data`    | `T?`     | `null`  | The response data                         |

### Usage Example

```csharp
// For simple internal service responses
public async Task<ApiResponse<User>> GetUserAsync(int id)
{
    var user = await _repository.FindByIdAsync(id);

    if (user == null)
    {
        return new ApiResponse<User>
        {
            Success = false,
            Message = "User not found"
        };
    }

    return new ApiResponse<User>
    {
        Success = true,
        Message = "User retrieved",
        Data = user
    };
}
```

---

## Common Patterns

### Controller with ResponseHelper

```csharp
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    [HttpGet("{id}")]
    public async Task<IActionResult> GetProduct(int id)
    {
        var product = await _productService.GetByIdAsync(id);

        if (product == null)
        {
            return NotFound(ResponseHelper.Error<object?, object>(
                data: null,
                code: "ERR-PRD-001",
                message: "Product not found"
            ));
        }

        return Ok(ResponseHelper.Success<object>(
            data: product,
            code: "SUC-PRD-001",
            message: "Product retrieved successfully"
        ));
    }

    [HttpPost]
    public async Task<IActionResult> CreateProduct(
        [FromBody] BaseRequest<CreateProductDto> request)
    {
        var product = await _productService.CreateAsync(request.Data);

        return Ok(ResponseHelper.Success<ProductDto, object, CreateProductDto>(
            data: product,
            code: "SUC-PRD-002",
            message: "Product created successfully",
            info: new InfoResponse
            {
                TransactionId = Guid.NewGuid().ToString(),
                OperationType = "Create",
                RecordIds = new List<string> { product.Id.ToString() },
                RecordCount = 1
            },
            request: request
        ));
    }
}
```

### Service Layer Pattern

```csharp
public class OrderService : IOrderService
{
    public async Task<BaseResponse<OrderDto, object>> CreateOrderAsync(
        BaseRequest<CreateOrderDto> request)
    {
        try
        {
            var order = await _repository.CreateAsync(request.Data);

            return ResponseHelper.Success<OrderDto, object, CreateOrderDto>(
                data: _mapper.Map<OrderDto>(order),
                code: "SUC-ORD-001",
                message: "Order created successfully",
                info: new InfoResponse
                {
                    TransactionId = Guid.NewGuid().ToString(),
                    Timestamp = DateTime.UtcNow.ToString("o"),
                    OperationType = "Create"
                },
                request: request
            );
        }
        catch (ValidationException ex)
        {
            return ResponseHelper.Error<OrderDto, object>(
                data: null,
                code: "ERR-ORD-001",
                message: ex.Message
            );
        }
    }
}
```
