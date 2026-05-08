# Error Handling

This document provides documentation for error handling classes in the `Sindika.AspNet.Response` namespace.

---

## Error Response Architecture

```
BaseResponse.Errors (List<ErrorResponse<Y>>)
└── ErrorResponse<T>
    ├── Data (optional context data)
    └── ErrorDetails (ErrorDetailResponse)
        ├── FormErrors (List<FormErrorResponse>)
        └── FieldErrors (List<FieldErrorResponse>)
```

---

## ErrorResponse\<T\>

Wrapper class for individual error entries.

### Definition

```csharp
public class ErrorResponse<T>
{
    [JsonPropertyName("data")]
    public T? Data { get; set; }

    [JsonPropertyName("errorDetails")]
    public ErrorDetailResponse? ErrorDetails { get; set; }
}
```

### Properties

| Property       | Type                   | JSON Name      | Description                        |
| -------------- | ---------------------- | -------------- | ---------------------------------- |
| `Data`         | `T?`                   | `data`         | Optional data related to the error |
| `ErrorDetails` | `ErrorDetailResponse?` | `errorDetails` | Detailed error information         |

---

## ErrorDetailResponse

Container for form-level and field-level errors.

### Definition

```csharp
public class ErrorDetailResponse
{
    [JsonPropertyName("formErrors")]
    public List<FormErrorResponse> FormErrors { get; set; } = new List<FormErrorResponse>();

    [JsonPropertyName("fieldErrors")]
    public List<FieldErrorResponse> FieldErrors { get; set; } = new List<FieldErrorResponse>();
}
```

### Properties

| Property      | Type                       | JSON Name     | Description                   |
| ------------- | -------------------------- | ------------- | ----------------------------- |
| `FormErrors`  | `List<FormErrorResponse>`  | `formErrors`  | Form-level validation errors  |
| `FieldErrors` | `List<FieldErrorResponse>` | `fieldErrors` | Field-level validation errors |

---

## FieldErrorResponse

Represents a validation error for a specific field.

### Definition

```csharp
public class FieldErrorResponse
{
    [JsonPropertyName("field")]
    public string Field { get; set; } = string.Empty;

    [JsonPropertyName("code")]
    public string Code { get; set; } = "ERR-INPT-007";

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}
```

### Properties

| Property  | Type     | JSON Name | Default          | Description                  |
| --------- | -------- | --------- | ---------------- | ---------------------------- |
| `Field`   | `string` | `field`   | `""`             | Name of the field with error |
| `Code`    | `string` | `code`    | `"ERR-INPT-007"` | Error code                   |
| `Message` | `string` | `message` | `""`             | Human-readable error message |

---

## FormErrorResponse

Represents errors affecting multiple fields.

### Definition

```csharp
public class FormErrorResponse
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = "ERR-INPT-007";

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("fields")]
    public required List<string> Fields { get; set; }
}
```

### Properties

| Property  | Type           | JSON Name | Required | Description            |
| --------- | -------------- | --------- | -------- | ---------------------- |
| `Code`    | `string`       | `code`    | No       | Error code             |
| `Message` | `string`       | `message` | No       | Human-readable message |
| `Fields`  | `List<string>` | `fields`  | **Yes**  | Related fields         |

---

## Usage Examples

### Creating Field Errors

```csharp
var fieldErrors = new List<FieldErrorResponse>
{
    new FieldErrorResponse
    {
        Field = "Email",
        Code = "ERR-INPT-001",
        Message = "Email is required"
    },
    new FieldErrorResponse
    {
        Field = "Password",
        Code = "ERR-INPT-003",
        Message = "Password must be at least 8 characters"
    }
};
```

### Creating Form Errors

```csharp
var formErrors = new List<FormErrorResponse>
{
    new FormErrorResponse
    {
        Code = "ERR-FRM-001",
        Message = "End date must be after start date",
        Fields = new List<string> { "StartDate", "EndDate" }
    }
};
```

### Complete Error Response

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
                },
                FormErrors = new List<FormErrorResponse>
                {
                    new FormErrorResponse
                    {
                        Code = "ERR-FRM-001",
                        Message = "At least one contact method required",
                        Fields = new List<string> { "Email", "Phone" }
                    }
                }
            }
        }
    }
);
```

### From ModelState

```csharp
public static BaseResponse<object?, object> CreateValidationErrorResponse(
    ModelStateDictionary modelState)
{
    var fieldErrors = modelState
        .Where(x => x.Value?.Errors.Count > 0)
        .SelectMany(x => x.Value!.Errors.Select(e => new FieldErrorResponse
        {
            Field = x.Key,
            Code = "ERR-INPT-007",
            Message = e.ErrorMessage
        }))
        .ToList();

    return ResponseHelper.Error<object?, object>(
        data: null,
        code: "ERR-VAL-001",
        message: "Validation failed",
        errors: new List<ErrorResponse<object>>
        {
            new ErrorResponse<object>
            {
                ErrorDetails = new ErrorDetailResponse { FieldErrors = fieldErrors }
            }
        }
    );
}
```

---

## JSON Examples

### Field Error Response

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
            "field": "Email",
            "code": "ERR-INPT-001",
            "message": "Email is required"
          }
        ]
      }
    }
  ]
}
```

### Mixed Form and Field Errors

```json
{
  "success": false,
  "code": "ERR-VAL-001",
  "message": "Validation failed",
  "error": [
    {
      "errorDetails": {
        "formErrors": [
          {
            "code": "ERR-FRM-001",
            "message": "Check-out date must be after check-in date",
            "fields": ["checkInDate", "checkOutDate"]
          }
        ],
        "fieldErrors": [
          {
            "field": "guestCount",
            "code": "ERR-INPT-005",
            "message": "Guest count must be between 1 and 10"
          }
        ]
      }
    }
  ]
}
```

---

## Common Error Codes

| Code           | Description                   |
| -------------- | ----------------------------- |
| `ERR-INPT-001` | Field is required             |
| `ERR-INPT-002` | Field exceeds maximum length  |
| `ERR-INPT-003` | Field is below minimum length |
| `ERR-INPT-004` | Invalid format                |
| `ERR-INPT-005` | Value out of range            |
| `ERR-INPT-006` | Duplicate value               |
| `ERR-INPT-007` | General input error (default) |
| `ERR-FRM-001`  | Form-level validation error   |
