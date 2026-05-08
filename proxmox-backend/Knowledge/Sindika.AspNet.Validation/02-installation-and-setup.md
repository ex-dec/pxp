# Installation and Setup

## Installation

Install the package via NuGet:

```bash
dotnet add package Sindika.AspNet.Validation
```

Or add the package reference directly to your `.csproj` file:

```xml
<PackageReference Include="Sindika.AspNet.Validation" Version="1.2.3" />
```

## Service Registration

### Step 1: Configure Validation Settings

Add the `ValidationSettings` section to your `appsettings.json`:

```json
{
  "ValidationSettings": {
    "InputValidators": {
      "JsonFormatValidator": [],
      "AllowedContentTypes": ["application/json", "text/plain"]
    }
  }
}
```

#### Configuration Properties

| Property                              | Type           | Required | Description                                                      |
| ------------------------------------- | -------------- | -------- | ---------------------------------------------------------------- |
| `InputValidators.JsonFormatValidator` | `List<string>` | No       | Reserved configuration for JSON format validation                |
| `InputValidators.AllowedContentTypes` | `List<string>` | **Yes**  | List of permitted Content-Type header values. Must not be empty. |

### Step 2: Register Services in `Program.cs`

```csharp
using Sindika.AspNet.Validation;
using Sindika.AspNet.Validation.ActionFilter;
using Sindika.AspNet.Validation.Configuration;

var builder = WebApplication.CreateBuilder(args);

// 1. Bind ValidationSettings from appsettings.json
builder.Services.Configure<ValidationSettings>(
    builder.Configuration.GetSection("ValidationSettings")
);

// 2. Register all validation services (input validators, etc.)
builder.Services.AddValidation();

// 3. Add controllers with the ValidateModelStateFilter
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelStateFilter>();
});
```

### What `AddValidation()` Does

The `AddValidation()` extension method performs the following:

1. **Registers a factory** for resolving all `IInputValidator` instances dynamically via `IEnumerable<IInputValidator>`.
2. **Auto-scans the assembly** for all classes implementing `IInputValidator` (using Scrutor) and registers them as singletons — **except** `ContentTypeValidator`.
3. **Manually registers `ContentTypeValidator`** as a singleton, injecting `AllowedContentTypes` from `ValidationSettings` and a logger instance.

> **Important**: If `AllowedContentTypes` is null or empty, `AddValidation()` will throw an `ArgumentException` at startup.

### Step 3: Configure Middleware Pipeline

```csharp
var app = builder.Build();

// Add input validation middleware (validates headers and body)
app.UseMiddleware<InputValidationMiddleware>();

// Standard ASP.NET Core middleware
app.UseRouting();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

## Complete Minimal Setup Example

### `Program.cs`

```csharp
using Sindika.AspNet.Validation;
using Sindika.AspNet.Validation.ActionFilter;
using Sindika.AspNet.Validation.Configuration;
using Sindika.AspNet.Validation.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Services.Configure<ValidationSettings>(
    builder.Configuration.GetSection("ValidationSettings")
);

// Services
builder.Services.AddValidation();
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelStateFilter>();
});

var app = builder.Build();

// Middleware pipeline
app.UseMiddleware<InputValidationMiddleware>();
app.UseRouting();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

### `appsettings.json`

```json
{
  "ValidationSettings": {
    "InputValidators": {
      "JsonFormatValidator": [],
      "AllowedContentTypes": ["application/json", "text/plain"]
    }
  }
}
```

### Example DTO with Validation Attributes

```csharp
using System.Text.Json.Serialization;
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.String;
using Sindika.AspNet.Validation.Attributes.Number;

public class CreateUserRequest
{
    [JsonPropertyName("name")]
    [Mandatory]
    [MinLength(2)]
    [MaxLength(100)]
    [Alpha]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    [Mandatory]
    [Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Invalid email format.")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("age")]
    [PositiveNumber]
    [Range(18, 120)]
    public int? Age { get; set; }
}
```

### Example Controller

```csharp
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    [HttpPost]
    public IActionResult CreateUser([FromBody] CreateUserRequest request)
    {
        // ValidateModelStateFilter handles validation errors automatically.
        // If execution reaches here, the model is valid.
        return Ok(new { message = "User created successfully!" });
    }
}
```

## Optional: DateTime Model Binder Setup

To enforce strict DateTime format parsing (ISO 8601), register the custom model binder provider:

```csharp
using Sindika.AspNet.Validation.Binders;

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelStateFilter>();

    // Insert DateTimeModelBinderProvider at the beginning of the provider list
    options.ModelBinderProviders.Insert(0, new DateTimeModelBinderProvider("yyyy-MM-ddTHH:mm:ss"));
});
```

## Optional: JSON DateTime Input Formatter

To handle DateTime format validation in JSON request bodies:

```csharp
using Sindika.AspNet.Validation.Formatters;
using Microsoft.AspNetCore.Mvc;

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelStateFilter>();

    // Add custom JSON DateTime input formatter
    options.InputFormatters.Insert(0, new JsonDateTimeInputFormatter(
        new JsonOptions(),
        "yyyy-MM-ddTHH:mm:ss"
    ));
});
```

## Validation Flow Summary

```
HTTP Request
    │
    ▼
┌─────────────────────────────────┐
│  InputValidationMiddleware      │  ← Validates headers + body (ContentType, JSON format)
│  (skips GET, OPTIONS, /swagger, │     Returns 400 with InputErrors on failure
│   /health, non-JSON content)    │
└─────────────────────────────────┘
    │ (passes)
    ▼
┌─────────────────────────────────┐
│  Model Binding                  │  ← DateTimeModelBinder, JsonDateTimeInputFormatter
└─────────────────────────────────┘
    │
    ▼
┌─────────────────────────────────┐
│  ValidateModelStateFilter       │  ← Validates model state (attributes on DTO properties)
│  (IActionFilter)                │     Returns 400 with FieldErrors on failure
└─────────────────────────────────┘
    │ (passes)
    ▼
┌─────────────────────────────────┐
│  Controller Action              │  ← Business logic executes only if validation passes
└─────────────────────────────────┘
```
