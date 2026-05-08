# Middleware and Action Filter

This document covers the two primary validation pipeline components: **InputValidationMiddleware** and **ValidateModelStateFilter**.

---

## InputValidationMiddleware

**Class**: `Sindika.AspNet.Validation.Middleware.InputValidationMiddleware`

Middleware that validates incoming HTTP request headers and body using all registered `IInputValidator` instances before the request reaches the controller.

### Registration

```csharp
app.UseMiddleware<InputValidationMiddleware>();
```

Place this middleware **before** routing and authorization in the pipeline.

### Constructor

```csharp
public InputValidationMiddleware(
    RequestDelegate next,
    IEnumerable<IInputValidator> validators,
    ILogger<InputValidationMiddleware> logger)
```

All `IInputValidator` implementations registered via `AddValidation()` are injected automatically.

### Execution Flow

1. **Path Exclusion**: Requests to `/swagger` and `/health` are skipped.
2. **Method Exclusion**: `GET` and `OPTIONS` requests are skipped.
3. **Content-Type Check**: Requests with no `Content-Type` header or non-JSON/non-text-plain content types are skipped.
4. **Body Reading**: The request body is read and buffered (stream position reset for downstream use).
5. **Validation Execution**: All registered `IInputValidator` instances are iterated and executed:
   - Headers are converted to a `Dictionary<string, string>`.
   - Body is passed as a raw `string`.
6. **Error Handling**: If any validator returns an error, a `400 Bad Request` response is returned with the collected `InputError` list.

### Skipped Paths and Methods

| Condition                                                | Action          |
| -------------------------------------------------------- | --------------- |
| Path starts with `/swagger`                              | Skip validation |
| Path starts with `/health`                               | Skip validation |
| HTTP method is `GET`                                     | Skip validation |
| HTTP method is `OPTIONS`                                 | Skip validation |
| `Content-Type` is null or empty                          | Skip validation |
| `Content-Type` is not `application/json` or `text/plain` | Skip validation |

### Error Response Format

When input validation fails, the middleware returns:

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
            "code": "ERR-INPT-001",
            "message": "Invalid input: Malformed JSON detected. Details: ..."
          }
        ]
      }
    }
  ]
}
```

**HTTP Status Code**: `400 Bad Request`

---

## ValidateModelStateFilter

**Class**: `Sindika.AspNet.Validation.ActionFilter.ValidateModelStateFilter`

An `IActionFilter` that intercepts invalid `ModelState` before the controller action executes, returning structured JSON error responses with field-level error grouping.

### Registration

```csharp
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelStateFilter>();
});
```

### How It Works

1. **Model State Check**: If `ModelState.IsValid` is `false`, the filter intercepts the request.
2. **Property Mapping**: Uses reflection to map C# property names to `[JsonPropertyName]` values, so error keys match the JSON contract.
3. **Error Grouping**: Groups `ModelState` errors by field name, creating a list of `FieldError` objects per field.
4. **Error Code Extraction**: For each error, matches the error message against validation attributes on the model:
   - If a matching attribute has an `ErrorCode` property, that code is used.
   - For `FormatException` (e.g., DateTime binding failure), returns `VAL-DTM-000`.
   - Fallback: `VAL-GEN-000`.
5. **Response**: Returns a `ValidationErrorResponse` with `400` status.

### Response Format

```json
{
  "success": false,
  "code": "ERR-INPT-007",
  "message": "Validation error: form or field have error validation",
  "error": [
    {
      "data": {
        "name": "",
        "email": "invalid-email",
        "age": -5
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

### Key Features

| Feature                      | Description                                                                                         |
| ---------------------------- | --------------------------------------------------------------------------------------------------- |
| **JsonPropertyName mapping** | Error field keys use `[JsonPropertyName]` values instead of C# property names                       |
| **Error code extraction**    | Reads `ErrorCode` property from the matched validation attribute via reflection                     |
| **FormatException handling** | Returns `VAL-DTM-000` for DateTime binding failures                                                 |
| **Data echo**                | The `data` field in the response contains the original posted model, enabling client-side debugging |
| **Fallback code**            | When no specific error code is found, returns `VAL-GEN-000`                                         |

### Error Code Mapping Logic

```
1. Is the exception a FormatException?
   └─ YES → Return "VAL-DTM-000"
   └─ NO → Continue

2. Find the validation attribute on the property where ErrorMessage matches
   └─ FOUND → Read the "ErrorCode" property from that attribute
   └─ NOT FOUND → Return "VAL-GEN-000" (fallback)
```

---

## Pipeline Diagram

```
Request → InputValidationMiddleware → [Model Binding] → ValidateModelStateFilter → Controller
              │                                              │
              ▼ (input errors)                               ▼ (field errors)
         400 Response with                            400 Response with
         inputErrors[]                                fieldErrors{}
         Code: "ERR-VAL-001"                          Code: "ERR-INPT-007"
```
