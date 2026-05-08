# Models and Error Responses

**Namespace**: `Sindika.AspNet.Validation.Models`

This document describes all error and response models used by the validation library. These models form the structured JSON error responses returned by `InputValidationMiddleware` and `ValidateModelStateFilter`.

---

## Model Hierarchy

```
ValidationErrorResponse
├── Success (bool)
├── Code (string)
├── Message (string)
└── Error (List<ValidationError>)
    └── ValidationError
        ├── Data (object?)
        └── ErrorDetails (ValidationErrorDetails)
            ├── InputErrors (List<InputError>?)
            ├── FormErrors (List<FormError>?)
            └── FieldErrors (Dictionary<string, List<FieldError>>?)
```

---

## ValidationErrorResponse

The top-level response wrapper returned on all validation failures.

```csharp
public class ValidationErrorResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("error")]
    public List<ValidationError> Error { get; set; } = new();
}
```

| Property  | JSON Key  | Type                    | Description                                                |
| --------- | --------- | ----------------------- | ---------------------------------------------------------- |
| `Success` | `success` | `bool`                  | Always `false` for validation errors                       |
| `Code`    | `code`    | `string?`               | Top-level error code (e.g., `ERR-VAL-001`, `ERR-INPT-007`) |
| `Message` | `message` | `string?`               | Human-readable error summary                               |
| `Error`   | `error`   | `List<ValidationError>` | List of validation error details                           |

---

## ValidationError

Contains the invalid data and associated error details.

```csharp
public class ValidationError
{
    [JsonPropertyName("data")]
    public object? Data { get; set; }

    [JsonPropertyName("errorDetails")]
    public required ValidationErrorDetails ErrorDetails { get; set; }
}
```

| Property       | JSON Key       | Type                     | Description                                                                                           |
| -------------- | -------------- | ------------------------ | ----------------------------------------------------------------------------------------------------- |
| `Data`         | `data`         | `object?`                | The request payload that failed validation (echoed back for debugging). `null` for middleware errors. |
| `ErrorDetails` | `errorDetails` | `ValidationErrorDetails` | Container for input, form, and field errors                                                           |

---

## ValidationErrorDetails

Container for three categories of validation errors. Uses `JsonIgnoreCondition.WhenWritingNull` to omit null categories from the response.

```csharp
public class ValidationErrorDetails
{
    [JsonPropertyName("inputErrors")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<InputError>? InputErrors { get; set; }

    [JsonPropertyName("formErrors")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<FormError>? FormErrors { get; set; }

    [JsonPropertyName("fieldErrors")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, List<FieldError>>? FieldErrors { get; set; }
}
```

| Property      | JSON Key      | Type                                    | Source                                   |
| ------------- | ------------- | --------------------------------------- | ---------------------------------------- |
| `InputErrors` | `inputErrors` | `List<InputError>?`                     | Populated by `InputValidationMiddleware` |
| `FormErrors`  | `formErrors`  | `List<FormError>?`                      | Populated by form-level validators       |
| `FieldErrors` | `fieldErrors` | `Dictionary<string, List<FieldError>>?` | Populated by `ValidateModelStateFilter`  |

---

## InputError

Represents an input-level validation error (e.g., invalid Content-Type, malformed JSON).

```csharp
public class InputError
{
    [JsonPropertyName("code")]
    public required string Code { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }
}
```

### Example JSON

```json
{
  "code": "ERR-INPT-001",
  "message": "Invalid input: Malformed JSON detected."
}
```

---

## FieldError

Represents a field-level validation error (e.g., attribute validation failure on a specific property).

```csharp
public class FieldError
{
    [JsonPropertyName("code")]
    public required string Code { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }
}
```

### Example JSON

```json
{
  "code": "VAL-GEN-001",
  "message": "This field is required."
}
```

---

## FormError

Represents a form-level validation error involving one or more fields.

```csharp
public class FormError
{
    [JsonPropertyName("code")]
    public required string Code { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }

    [JsonPropertyName("fields")]
    public List<string> Fields { get; set; } = new();
}
```

### Example JSON

```json
{
  "code": "FORM-ERR-001",
  "message": "Start date must be before end date.",
  "fields": ["startDate", "endDate"]
}
```

---

## GroupedFieldError

Represents grouped errors for a specific field. Used internally for organizing field errors.

```csharp
public class GroupedFieldError
{
    [JsonPropertyName("field")]
    public string Field { get; set; } = string.Empty;

    public List<FieldError> Items { get; set; } = new();
}
```

---

## ValidationResponse

Extends `System.ComponentModel.DataAnnotations.ValidationResult` with an optional error code and additional data dictionary. Used as the return type for `IInputValidator.Validate()`.

```csharp
public class ValidationResponse : ValidationResult
{
    public string? ErrorCode { get; set; }
    public Dictionary<string, object> AdditionalData { get; } = new();

    public ValidationResponse(
        string errorMessage,
        string? errorCode = null,
        IEnumerable<string>? memberNames = null)
        : base(errorMessage, memberNames ?? Enumerable.Empty<string>())
    {
        ErrorCode = errorCode;
    }

    public void AddData(string key, object value)
    {
        AdditionalData[key] = value;
    }
}
```

### Usage in Validators

```csharp
// Success (empty error message = valid)
return new ValidationResponse(string.Empty);

// Failure
return new ValidationResponse(
    "Invalid Content-Type.",
    "ERR-INPT-004"
);
```

---

## Complete Response Examples

### Input Validation Error (from Middleware)

```json
{
  "success": false,
  "code": "ERR-VAL-001",
  "message": "Input Validation Error",
  "error": [
    {
      "data": null,
      "errorDetails": {
        "inputErrors": [
          {
            "code": "ERR-INPT-003",
            "message": "Missing or empty Content-Type header."
          }
        ]
      }
    }
  ]
}
```

### Field Validation Error (from Action Filter)

```json
{
  "success": false,
  "code": "ERR-INPT-007",
  "message": "Validation error: form or field have error validation",
  "error": [
    {
      "data": {
        "name": "",
        "email": "not-an-email",
        "age": -1
      },
      "errorDetails": {
        "fieldErrors": {
          "name": [
            {
              "code": "VAL-GEN-001",
              "message": "This field is required."
            }
          ],
          "email": [
            {
              "code": "VAL-GEN-006",
              "message": "The field value does not match the required format."
            }
          ],
          "age": [
            {
              "code": "VAL-NUM-005",
              "message": "The value must be a positive number."
            }
          ]
        }
      }
    }
  ]
}
```
