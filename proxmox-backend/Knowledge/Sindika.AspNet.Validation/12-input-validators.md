# Input Validators

This document covers the input validators — classes that validate HTTP request headers and body at the middleware level, and the Input-Format validators that implement the `IValidator` interface for HttpContext-level validation.

---

## Core Interfaces

### IInputValidator

```csharp
namespace Sindika.AspNet.Validation.Common.Interfaces
{
    public interface IInputValidator
    {
        ValidationResponse Validate(Dictionary<string, string> headers, string body);
    }
}
```

Input validators are invoked by `InputValidationMiddleware` and receive parsed headers and the raw request body string. They return a `ValidationResponse` object.

### IValidator

```csharp
namespace Sindika.AspNet.Validation.Common.Interfaces
{
    public interface IValidator
    {
        string Name { get; }
        int Priority { get; }
        bool IsCritical { get; }
        Task ValidateAsync(HttpContext context);
    }
}
```

The `IValidator` interface is used by Input-Format validators that operate at the HttpContext level. These validators have:

- **Name**: Human-readable identifier
- **Priority**: Execution order (lower = first)
- **IsCritical**: If `true`, validation failure stops the pipeline

---

## Input Validators (IInputValidator)

These validators are registered automatically by `AddValidation()` and run inside `InputValidationMiddleware`.

### ContentTypeValidator

**Namespace**: `Sindika.AspNet.Validation.Input`

Validates the `Content-Type` header against a configured list of allowed values.

| Scenario                          | Error Code     | Error Message                                                              |
| --------------------------------- | -------------- | -------------------------------------------------------------------------- |
| Missing/empty Content-Type header | `ERR-INPT-003` | `"Missing or empty Content-Type header."`                                  |
| Content-Type not in allowed list  | `ERR-INPT-004` | `"Invalid Content-Type. Allowed values are: {list}. Received: '{value}'."` |

**Configuration**: Set allowed content types in `appsettings.json`:

```json
{
  "ValidationSettings": {
    "InputValidators": {
      "AllowedContentTypes": ["application/json", "text/plain"]
    }
  }
}
```

**Behavior**:

- Uses a `HashSet<string>` with case-insensitive comparison for O(1) lookup.
- Registered manually by `AddValidation()` with injected allowed content types from settings.
- Throws `ArgumentException` if `AllowedContentTypes` is null or empty.

### JsonFormatValidator

**Namespace**: `Sindika.AspNet.Validation.Input`

Validates that the request body is valid JSON.

| Scenario         | Error Code     | Error Message                                                  |
| ---------------- | -------------- | -------------------------------------------------------------- |
| Malformed JSON   | `ERR-INPT-001` | `"Invalid input: Malformed JSON detected. Details: {details}"` |
| Unexpected error | `ERR-INPT-002` | `"Unexpected error during JSON validation: {details}"`         |

**Behavior**:

- Attempts `JsonSerializer.Deserialize<JsonElement>(body)` to validate JSON.
- `null` body is considered valid (allows requests without body).
- Registered automatically by `AddValidation()` assembly scanning.

---

## Field Validators

### MandatoryValidator

**Namespace**: `Sindika.AspNet.Validation.Field`

A simple static validator used internally by `MandatoryAttribute`. Provides the `IsMandatory(object value)` method for checking if a value is non-null and non-empty.

---

## Input-Format Validators (IValidator)

These 29 validators implement the `IValidator` interface and operate at the `HttpContext` level. They are organized into 9 sub-categories.

### Security Validators

Located in `Validators/Input-Format/InputSecurity/`

All security validators extend `BaseInputSecurityValidator`, which provides a common validation pipeline using `SecurityRegexHelper`.

| Validator                   | Description                                                                                                                  |
| --------------------------- | ---------------------------------------------------------------------------------------------------------------------------- |
| `XSSValidator`              | Detects Cross-Site Scripting (XSS) patterns: script tags, JavaScript protocol, event handlers, HTML tags, alert/prompt calls |
| `SQLInjectionValidator`     | Detects SQL Injection patterns: SELECT/INSERT/UPDATE/DELETE/DROP, OR 1=1, comment sequences, semicolons                      |
| `CommandInjectionValidator` | Detects Command Injection patterns: exec, system, cmd, sh, bash, curl, wget, powershell                                      |
| `PathTraversalValidator`    | Detects Path Traversal patterns: `../`, `..\`, `~/`, `~\`                                                                    |

### Content Validators

Located in `Validators/Input-Format/Content/`

| Validator                   | Description                                                               |
| --------------------------- | ------------------------------------------------------------------------- |
| `RequiredFields`            | Validates that required fields are present in the JSON body               |
| `NonEmptyFieldsValidator`   | Validates that specified fields are non-empty                             |
| `FieldDataTypesValidator`   | Validates that field values match expected data types (string, int, bool) |
| `UnexpectedFieldsValidator` | Detects unexpected/unknown fields in the request                          |

### Content Structure Validators

Located in `Validators/Input-Format/ContentStructure/`

| Validator                        | Description                                               |
| -------------------------------- | --------------------------------------------------------- |
| `NestedJsonStructureValidator`   | Validates nested JSON structure depth and correctness     |
| `FieldLengthConstraints`         | Validates string field length constraints in JSON body    |
| `ArrayFieldConstraintsValidator` | Validates array field constraints (length, element types) |

### Encoding Validators

Located in `Validators/Input-Format/EncodingValidate/`

| Validator                     | Description                                 |
| ----------------------------- | ------------------------------------------- |
| `EncodingValidator`           | Validates request body encoding (UTF-8)     |
| `RejectBinaryInput`           | Rejects binary input in the request body    |
| `SpecialCharactersValidation` | Validates for restricted special characters |

### File Upload Validators

Located in `Validators/Input-Format/FileUpload/`

| Validator           | Description                  |
| ------------------- | ---------------------------- |
| `FileSizeValidator` | Validates uploaded file size |
| `FileTypeValidator` | Validates uploaded file type |

### Input Format Validators

Located in `Validators/Input-Format/InputFormat/`

| Validator              | Description                                    |
| ---------------------- | ---------------------------------------------- |
| `ContentTypeValidator` | Validates Content-Type at the IValidator level |
| `JsonFormatValidator`  | Validates JSON format at the IValidator level  |
| `InputStreamValidator` | Validates the input stream                     |
| `MediaTypeValidator`   | Validates media types                          |

### Protocol Validators

Located in `Validators/Input-Format/ProtocolValidator/`

| Validator              | Description                     |
| ---------------------- | ------------------------------- |
| `HeadersValidator`     | Validates required HTTP headers |
| `HttpMethodValidator`  | Validates HTTP method           |
| `HttpVersionValidator` | Validates HTTP version          |

### Request Context Validators

Located in `Validators/Input-Format/RequestContext/`

| Validator            | Description                     |
| -------------------- | ------------------------------- |
| `IPAddressValidator` | Validates client IP address     |
| `OriginValidator`    | Validates the Origin header     |
| `UserAgentValidator` | Validates the User-Agent header |

### Request Size Validators

Located in `Validators/Input-Format/RequestSize/`

| Validator              | Description                    |
| ---------------------- | ------------------------------ |
| `HeaderSizeValidator`  | Validates total header size    |
| `PayloadSizeValidator` | Validates request payload size |

---

## Summary: Input Validator Error Codes

| Error Code     | Source                                   | Description                      |
| -------------- | ---------------------------------------- | -------------------------------- |
| `ERR-INPT-001` | `JsonFormatValidator` (IInputValidator)  | Malformed JSON body              |
| `ERR-INPT-002` | `JsonFormatValidator` (IInputValidator)  | Unexpected JSON validation error |
| `ERR-INPT-003` | `ContentTypeValidator` (IInputValidator) | Missing Content-Type header      |
| `ERR-INPT-004` | `ContentTypeValidator` (IInputValidator) | Invalid Content-Type             |
| `ERR-INPT-007` | `ValidateModelStateFilter`               | Field validation errors present  |
| `ERR-VAL-001`  | `InputValidationMiddleware`              | Input validation failed          |
