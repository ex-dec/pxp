# Validation Attributes — General

**Namespace**: `Sindika.AspNet.Validation.Attributes.General`

General-purpose validation attributes for common validation scenarios. All attributes extend `System.ComponentModel.DataAnnotations.ValidationAttribute`.

> **Important**: All attributes in this library allow `null` or empty values by default. Use `[Mandatory]` to enforce that a field is required. This design allows flexible composition — you can apply format validations independently of required-field checks.

---

## MandatoryAttribute

Ensures a field is not null, empty, or whitespace. This is the library's equivalent of `[Required]`, using the internal `MandatoryValidator` logic.

| Property       | Type     | Default                     | Description                                      |
| -------------- | -------- | --------------------------- | ------------------------------------------------ |
| `ErrorCode`    | `string` | `"VAL-GEN-001"`             | The error code returned on validation failure    |
| `ErrorMessage` | `string` | `"This field is required."` | The error message returned on validation failure |

**Namespace**: `Sindika.AspNet.Validation.Attributes.General`

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.General;

public class CreateItemRequest
{
    [Mandatory]
    public string Name { get; set; } = string.Empty;

    [Mandatory(ErrorMessage = "Email address is required.", ErrorCode = "CUSTOM-001")]
    public string Email { get; set; } = string.Empty;
}
```

### Behavior

- Returns `ValidationResult.Success` if value is **not** null/empty/whitespace.
- Returns validation error if value is null, empty string, or whitespace-only.
- Uses `MandatoryValidator.IsMandatory(value)` internally.

---

## MinLengthAttribute

Ensures a string field meets a specified minimum character length.

| Property       | Type     | Default                                                  | Description                                   |
| -------------- | -------- | -------------------------------------------------------- | --------------------------------------------- |
| `MinLength`    | `int`    | _(constructor param)_                                    | The minimum length required                   |
| `ErrorCode`    | `string` | `"VAL-GEN-002"`                                          | The error code returned on validation failure |
| `ErrorMessage` | `string` | `"The field must have at least {MinLength} characters."` | Dynamic error message                         |

### Constructor

```csharp
public MinLengthAttribute(int minLength)
```

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.General;

public class UpdateProfileRequest
{
    [Mandatory]
    [MinLength(3)]
    public string Username { get; set; } = string.Empty;

    [MinLength(8, ErrorCode = "PWD-001", ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = string.Empty;
}
```

### Behavior

- Allows null/empty values (use `[Mandatory]` if the field is required).
- Validates only if the value is a non-null, non-whitespace string.
- Returns validation error if `string.Length < MinLength`.

---

## MaxLengthAttribute

Ensures a string field does not exceed a specified maximum character length.

| Property       | Type     | Default                                             | Description                                   |
| -------------- | -------- | --------------------------------------------------- | --------------------------------------------- |
| `MaxLength`    | `int`    | _(constructor param)_                               | The maximum length allowed                    |
| `ErrorCode`    | `string` | `"VAL-GEN-003"`                                     | The error code returned on validation failure |
| `ErrorMessage` | `string` | `"The field cannot exceed {MaxLength} characters."` | Dynamic error message                         |

### Constructor

```csharp
public MaxLengthAttribute(int maxLength)
```

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.General;

public class CreatePostRequest
{
    [Mandatory]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(5000)]
    public string? Description { get; set; }
}
```

### Behavior

- Allows null/empty values.
- Returns validation error if `string.Length > MaxLength`.

---

## ExactLengthAttribute

Ensures a string field has exactly the specified number of characters.

| Property       | Type     | Default                                                 | Description                                   |
| -------------- | -------- | ------------------------------------------------------- | --------------------------------------------- |
| `Length`       | `int`    | _(constructor param)_                                   | The exact length required                     |
| `ErrorCode`    | `string` | `"VAL-GEN-004"`                                         | The error code returned on validation failure |
| `ErrorMessage` | `string` | `"The field must be exactly {Length} characters long."` | Dynamic error message                         |

### Constructor

```csharp
public ExactLengthAttribute(int length)
```

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.General;

public class VerifyOtpRequest
{
    [Mandatory]
    [ExactLength(6)]
    public string OtpCode { get; set; } = string.Empty;

    [ExactLength(16)]
    public string? CardNumber { get; set; }
}
```

### Behavior

- Allows null/empty values.
- Returns validation error if `string.Length != Length`.

---

## UniqueAttribute

Validates that a value is unique by invoking a service method from the DI container at validation time. This enables database-level uniqueness checks directly from model validation.

| Property       | Type     | Default                                           | Description                                   |
| -------------- | -------- | ------------------------------------------------- | --------------------------------------------- |
| `ErrorCode`    | `string` | `"VAL-GEN-005"`                                   | The error code returned on validation failure |
| `ErrorMessage` | `string` | `"This value already exists. It must be unique."` | The error message                             |

### Constructor

```csharp
public UniqueAttribute(Type serviceType, string methodName)
```

| Parameter     | Type     | Description                                                                                    |
| ------------- | -------- | ---------------------------------------------------------------------------------------------- |
| `serviceType` | `Type`   | The type of the service registered in DI that contains the uniqueness check method             |
| `methodName`  | `string` | The name of the method to invoke. Must accept a single parameter (the value) and return `bool` |

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.General;

// 1. Define the service interface and implementation
public interface IUserService
{
    bool IsEmailUnique(object email);
}

public class UserService : IUserService
{
    private readonly AppDbContext _context;

    public UserService(AppDbContext context) => _context = context;

    public bool IsEmailUnique(object email)
    {
        return !_context.Users.Any(u => u.Email == email.ToString());
    }
}

// 2. Register the service in DI
builder.Services.AddScoped<IUserService, UserService>();

// 3. Use the attribute on the DTO
public class RegisterUserRequest
{
    [Mandatory]
    [Unique(typeof(IUserService), "IsEmailUnique")]
    public string Email { get; set; } = string.Empty;
}
```

### Behavior

- Allows null values.
- Resolves `serviceType` from the DI container via `ValidationContext.GetService()`.
- Invokes `methodName` with the field value as the argument.
- Throws `InvalidOperationException` if the service is not registered, the method is not found, or the method does not return `bool`.
- Returns validation error if the method returns `false` (value is not unique).

---

## RegexAttribute

Validates that a field value matches a specified regular expression pattern.

| Property       | Type     | Default                                                 | Description                                   |
| -------------- | -------- | ------------------------------------------------------- | --------------------------------------------- |
| `ErrorCode`    | `string` | `"VAL-GEN-006"`                                         | The error code returned on validation failure |
| `ErrorMessage` | `string` | `"The field value does not match the required format."` | The error message                             |

### Constructor

```csharp
public RegexAttribute(string pattern)
```

| Parameter | Type     | Description                                     |
| --------- | -------- | ----------------------------------------------- |
| `pattern` | `string` | The regular expression pattern to match against |

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.General;

public class ContactRequest
{
    [Mandatory]
    [Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Invalid email format.")]
    public string Email { get; set; } = string.Empty;

    [Regex(@"^\d{4}-\d{4}-\d{4}$", ErrorMessage = "Must be in format XXXX-XXXX-XXXX.")]
    public string? LicenseKey { get; set; }
}
```

### Behavior

- Allows null/empty values.
- Uses `System.Text.RegularExpressions.Regex.IsMatch()` for pattern matching.
- Returns validation error if the value does not match the pattern.

---

## Summary Table

| Attribute                | Error Code    | Constructor Params                    | Description                             |
| ------------------------ | ------------- | ------------------------------------- | --------------------------------------- |
| `[Mandatory]`            | `VAL-GEN-001` | _(none)_                              | Field must not be null/empty/whitespace |
| `[MinLength(n)]`         | `VAL-GEN-002` | `int minLength`                       | Minimum string length                   |
| `[MaxLength(n)]`         | `VAL-GEN-003` | `int maxLength`                       | Maximum string length                   |
| `[ExactLength(n)]`       | `VAL-GEN-004` | `int length`                          | Exact string length                     |
| `[Unique(type, method)]` | `VAL-GEN-005` | `Type serviceType, string methodName` | DI-based uniqueness check               |
| `[Regex(pattern)]`       | `VAL-GEN-006` | `string pattern`                      | Regex pattern matching                  |
