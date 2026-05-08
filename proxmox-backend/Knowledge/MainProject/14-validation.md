# Validation

## Introduction

The boilerplate uses `Sindika.AspNet.Validation` for input validation. This library provides custom validation attributes, an action filter (`ValidateModelStateFilter`), and middleware (`InputValidationMiddleware`) that work together to validate incoming request data before it reaches controllers.

---

## Validation Pipeline

```
Request ──►
  1. InputValidationMiddleware (reads body, validates attributes)
  2. ValidateModelStateFilter (ASP.NET model state validation)
  3. Controller Action Method
```

---

## Configuration

### `appsettings.json`

```json
{
  "ValidationSettings": {
    "IsEnabled": true
  }
}
```

### Registration in `Program.cs`

```csharp
// Configure validation settings
builder.Services.Configure<ValidationSettings>(
    builder.Configuration.GetSection("ValidationSettings"));

// Add ValidateModelStateFilter to controllers
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelStateFilter>();
});

// Suppress default ASP.NET model state filter
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

// Add middleware
app.UseMiddleware<InputValidationMiddleware>();
```

---

## Validation Attributes

The following attributes from `Sindika.AspNet.Validation.Attributes` are used on request model properties:

### `[Mandatory]`

Ensures the field has a non-null, non-empty, non-whitespace value:

```csharp
[Mandatory]
public string Name { get; set; } = string.Empty;
```

### `[MaxLength(n)]`

Restricts maximum string length:

```csharp
[MaxLength(255)]
public string Name { get; set; } = string.Empty;
```

### `[SnakeCase]`

Ensures the value follows `snake_case` format:

```csharp
[SnakeCase]
public string Code { get; set; } = string.Empty;
```

### `[PositiveNumber]`

Ensures numeric value is zero or positive:

```csharp
[PositiveNumber]
public int Order { get; set; } = 0;
```

### `[MinValue(n)]`

Ensures numeric value meets a minimum threshold:

```csharp
[MinValue(1)]
public int Quantity { get; set; } = 1;
```

---

## Request Model Pattern

Validation attributes are applied to request models in the `API/Models/` directory:

```csharp
using Sindika.AspNet.Validation.Attributes;

namespace Sindika.AspNet.{AppCode}.API.Models.{Feature}
{
    public class {Feature}Request
    {
        [Mandatory]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Mandatory]
        [MaxLength(255)]
        [SnakeCase]
        public string Code { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [PositiveNumber]
        public int Order { get; set; } = 0;
    }
}
```

### Concrete Example: `ExampleRequest`

```csharp
using Sindika.AspNet.Validation.Attributes;

namespace Sindika.AspNet.App000.API.Models.Example
{
    public class ExampleRequest
    {
        [Mandatory]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [SnakeCase]
        [Mandatory]
        [MaxLength(255)]
        public string Code { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [PositiveNumber]
        public int Order { get; set; } = 0;
    }
}
```

---

## Validation Error Response

When validation fails, the middleware returns a `400 Bad Request`:

```json
{
  "success": false,
  "code": "ERR-004-BADREQUEST",
  "message": "Validation failed",
  "data": null,
  "error": {
    "errors": [
      {
        "field": "Name",
        "message": "Name is required"
      },
      {
        "field": "Code",
        "message": "Code must be in snake_case format"
      }
    ]
  }
}
```

---

## ValidateModelStateFilter

The `ValidateModelStateFilter` is an action filter that:

1. Checks `ModelState.IsValid` before the action executes
2. If invalid, returns a `400 Bad Request` with validation errors
3. Works with both standard `DataAnnotations` and Sindika validation attributes

Registration:

```csharp
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelStateFilter>();
});
```

---

## Best Practices

1. **Always validate request models** — Apply appropriate validation attributes to all request model properties.

2. **Use `[Mandatory]` instead of `[Required]`** — The Sindika `[Mandatory]` attribute provides consistent error messages.

3. **Apply `[SnakeCase]` to code fields** — All `Code` properties should use snake_case format.

4. **Set `[MaxLength]` on strings** — Prevents database overflow errors.

5. **Validate at the API layer only** — Request models in `API/Models/` carry validation attributes. DTOs in the Application layer do not.

6. **Request models vs DTOs** — Request models validate user input; Param DTOs carry validated data to the service layer with `CreatedBy`/`UpdatedBy` fields.
