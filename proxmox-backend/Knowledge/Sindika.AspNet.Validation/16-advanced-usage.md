# Advanced Usage

This document covers advanced usage patterns, custom extension strategies, and end-to-end integration examples for the Sindika.AspNet.Validation library.

---

## Combining Multiple Validation Attributes

Validation attributes can be stacked on a single property. They are evaluated independently — all failing attributes will produce their own error in the response.

### Example: Comprehensive User Registration DTO

```csharp
using System.Text.Json.Serialization;
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.String;
using Sindika.AspNet.Validation.Attributes.Number;
using Sindika.AspNet.Validation.Attributes.Phone;

public class RegisterUserRequest
{
    [JsonPropertyName("username")]
    [Mandatory]
    [MinLength(3)]
    [MaxLength(30)]
    [AlphaNumeric]
    [NoWhiteSpace]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    [Mandatory]
    [Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Invalid email format.")]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("password")]
    [Mandatory]
    [MinLength(8)]
    [MaxLength(64)]
    public string Password { get; set; } = string.Empty;

    [JsonPropertyName("full_name")]
    [Mandatory]
    [AlphaSpaceQuote]
    [MinLength(2)]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("phone")]
    [Mandatory]
    [PhoneCountryCodeRequired]
    [ValidPhoneFormat]
    public string Phone { get; set; } = string.Empty;

    [JsonPropertyName("age")]
    [PositiveNumber]
    [Range(18, 120)]
    [WholeNumber]
    public int? Age { get; set; }
}
```

---

## Custom Error Codes

All validation attributes support overriding the default `ErrorCode`:

```csharp
[Mandatory(ErrorCode = "USER-001", ErrorMessage = "Username is required.")]
public string Username { get; set; }

[MinLength(8, ErrorCode = "PWD-LENGTH", ErrorMessage = "Password must be at least 8 characters.")]
public string Password { get; set; }
```

This is useful for mapping errors to front-end localization keys or business-specific codes.

---

## Custom Validation Attributes

You can create custom validation attributes following the same pattern used by the library.

### Step 1: Create the Attribute

```csharp
using System.ComponentModel.DataAnnotations;

namespace MyApp.Validation.Attributes
{
    public class NoConsecutiveSpacesAttribute : ValidationAttribute
    {
        public string ErrorCode { get; set; } = "CUSTOM-001";

        public NoConsecutiveSpacesAttribute()
        {
            ErrorMessage = "The field must not contain consecutive spaces.";
        }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
            {
                return ValidationResult.Success;
            }

            if (value.ToString()!.Contains("  "))
            {
                var memberNames = validationContext.MemberName != null
                    ? new[] { validationContext.MemberName }
                    : Array.Empty<string>();

                return new ValidationResult(ErrorMessage, memberNames);
            }

            return ValidationResult.Success;
        }
    }
}
```

### Step 2: Use the Attribute

```csharp
[Mandatory]
[NoConsecutiveSpaces]
public string Description { get; set; }
```

### Key Implementation Rules

1. **Always include an `ErrorCode` property** so `ValidateModelStateFilter` can extract it.
2. **Allow null/empty values** and return `ValidationResult.Success` for them (let `[Mandatory]` handle required check).
3. **Include `memberNames`** in the `ValidationResult` constructor for proper field mapping.

---

## Custom IInputValidator

Create custom input validators that plug into the `InputValidationMiddleware` pipeline.

### Step 1: Implement IInputValidator

```csharp
using Sindika.AspNet.Validation.Common.Interfaces;
using Sindika.AspNet.Validation.Models;

namespace MyApp.Validation.Validators
{
    public class ApiKeyValidator : IInputValidator
    {
        private static readonly ValidationResponse SuccessResult = new ValidationResponse(string.Empty);
        private readonly string _expectedApiKey;

        public ApiKeyValidator(string expectedApiKey)
        {
            _expectedApiKey = expectedApiKey;
        }

        public ValidationResponse Validate(Dictionary<string, string> headers, string body)
        {
            if (!headers.TryGetValue("X-API-Key", out var apiKey) || string.IsNullOrWhiteSpace(apiKey))
            {
                return new ValidationResponse("Missing X-API-Key header.", "ERR-AUTH-001");
            }

            if (apiKey != _expectedApiKey)
            {
                return new ValidationResponse("Invalid API key.", "ERR-AUTH-002");
            }

            return SuccessResult;
        }
    }
}
```

### Step 2: Register the Validator

```csharp
// In Program.cs, after AddValidation()
builder.Services.AddSingleton<IInputValidator>(provider =>
{
    var apiKey = builder.Configuration["Security:ApiKey"];
    return new ApiKeyValidator(apiKey!);
});
```

The validator will be automatically picked up by `InputValidationMiddleware` since it resolves all `IInputValidator` instances.

---

## Custom IValidator (HttpContext-level)

For validators that need access to the full `HttpContext`:

```csharp
using Microsoft.AspNetCore.Http;
using Sindika.AspNet.Validation.Common.Interfaces;

namespace MyApp.Validation.Validators
{
    public class RateLimitValidator : IValidator
    {
        public string Name => "RateLimitValidator";
        public int Priority => 1;
        public bool IsCritical => true;

        public async Task ValidateAsync(HttpContext context)
        {
            // Access full HttpContext for rate limiting logic
            var clientIp = context.Connection.RemoteIpAddress?.ToString();
            // Implement rate limiting logic...
        }
    }
}
```

---

## Using UniqueAttribute with Database Checks

### Service Interface

```csharp
public interface IProductService
{
    bool IsSkuUnique(object sku);
    bool IsNameUnique(object name);
}
```

### Service Implementation

```csharp
public class ProductService : IProductService
{
    private readonly AppDbContext _ctx;

    public ProductService(AppDbContext ctx) => _ctx = ctx;

    public bool IsSkuUnique(object sku)
        => !_ctx.Products.Any(p => p.Sku == sku.ToString());

    public bool IsNameUnique(object name)
        => !_ctx.Products.Any(p => p.Name == name.ToString());
}
```

### DTO Usage

```csharp
public class CreateProductRequest
{
    [JsonPropertyName("sku")]
    [Mandatory]
    [ExactLength(10)]
    [Unique(typeof(IProductService), "IsSkuUnique")]
    public string Sku { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    [Mandatory]
    [Unique(typeof(IProductService), "IsNameUnique")]
    public string Name { get; set; } = string.Empty;
}
```

### DI Registration

```csharp
builder.Services.AddScoped<IProductService, ProductService>();
```

---

## Complete End-to-End Example

### `appsettings.json`

```json
{
  "ValidationSettings": {
    "InputValidators": {
      "JsonFormatValidator": [],
      "AllowedContentTypes": ["application/json"]
    }
  }
}
```

### `Program.cs`

```csharp
using Sindika.AspNet.Validation;
using Sindika.AspNet.Validation.ActionFilter;
using Sindika.AspNet.Validation.Binders;
using Sindika.AspNet.Validation.Configuration;
using Sindika.AspNet.Validation.Formatters;
using Sindika.AspNet.Validation.Middleware;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ValidationSettings>(
    builder.Configuration.GetSection("ValidationSettings")
);

builder.Services.AddValidation();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelStateFilter>();
    options.ModelBinderProviders.Insert(0, new DateTimeModelBinderProvider("yyyy-MM-ddTHH:mm:ss"));
    options.InputFormatters.Insert(0, new JsonDateTimeInputFormatter(
        new JsonOptions(),
        "yyyy-MM-ddTHH:mm:ss"
    ));
});

var app = builder.Build();

app.UseMiddleware<InputValidationMiddleware>();
app.UseRouting();
app.UseAuthorization();
app.MapControllers();

app.Run();
```

### `CreateOrderRequest.cs`

```csharp
using System.Text.Json.Serialization;
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.String;
using Sindika.AspNet.Validation.Attributes.Number;
using Sindika.AspNet.Validation.Attributes.DateTime;

public class CreateOrderRequest
{
    [JsonPropertyName("order_number")]
    [Mandatory]
    [StartWith("ORD-")]
    [ExactLength(12)]
    public string OrderNumber { get; set; } = string.Empty;

    [JsonPropertyName("customer_name")]
    [Mandatory]
    [AlphaSpaceQuote]
    [MinLength(2)]
    [MaxLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [JsonPropertyName("quantity")]
    [Mandatory]
    [PositiveNumber]
    [WholeNumber]
    [Range(1, 10000)]
    public int Quantity { get; set; }

    [JsonPropertyName("unit_price")]
    [Mandatory]
    [PositiveNumber]
    [DecimalPlaces(2)]
    [Range(0.01, 999999.99)]
    public decimal UnitPrice { get; set; }

    [JsonPropertyName("status")]
    [Mandatory]
    [StringOptions("pending", "confirmed", "shipped", "delivered")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("order_date")]
    [Mandatory]
    [DateTimeRange("2020-01-01", "2030-12-31")]
    public DateTime OrderDate { get; set; }
}
```

### `OrdersController.cs`

```csharp
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    [HttpPost]
    public IActionResult CreateOrder([FromBody] CreateOrderRequest request)
    {
        // If execution reaches here, all validations passed:
        // 1. InputValidationMiddleware validated Content-Type and JSON format
        // 2. ValidateModelStateFilter validated all attribute constraints

        return Ok(new
        {
            success = true,
            message = "Order created successfully!",
            data = new
            {
                orderNumber = request.OrderNumber,
                total = request.Quantity * request.UnitPrice
            }
        });
    }
}
```

### Example Error Response

**Request**:

```json
POST /api/orders
Content-Type: application/json

{
  "order_number": "INV-001",
  "customer_name": "",
  "quantity": -5,
  "unit_price": 99.999,
  "status": "cancelled",
  "order_date": "2019-01-01T00:00:00"
}
```

**Response** (400 Bad Request):

```json
{
  "success": false,
  "code": "ERR-INPT-007",
  "message": "Validation error: form or field have error validation",
  "error": [
    {
      "data": {
        "order_number": "INV-001",
        "customer_name": "",
        "quantity": -5,
        "unit_price": 99.999,
        "status": "cancelled",
        "order_date": "2019-01-01T00:00:00"
      },
      "errorDetails": {
        "fieldErrors": {
          "order_number": [
            {
              "code": "VAL-STR-003",
              "message": "The field must start with 'ORD-'."
            },
            {
              "code": "VAL-GEN-004",
              "message": "The field must be exactly 12 characters long."
            }
          ],
          "customer_name": [
            {
              "code": "VAL-GEN-001",
              "message": "This field is required."
            }
          ],
          "quantity": [
            {
              "code": "VAL-NUM-005",
              "message": "The value must be a positive number."
            }
          ],
          "unit_price": [
            {
              "code": "VAL-NUM-004",
              "message": "The value cannot have more than 2 decimal places."
            }
          ],
          "status": [
            {
              "code": "VAL-STR-006",
              "message": "The field must contain one of the following options: pending, confirmed, shipped, delivered."
            }
          ],
          "order_date": [
            {
              "code": "VAL-DTM-001",
              "message": "The value must be between 01/01/2020 00:00:00 and 12/31/2030 00:00:00."
            }
          ]
        }
      }
    }
  ]
}
```

---

## Best Practices

1. **Always use `[Mandatory]` for required fields** — other attributes allow null/empty values by default.
2. **Always add `[JsonPropertyName]`** on DTO properties so field names in error responses match the API contract.
3. **Order attributes logically**: `[Mandatory]` first, then format/type checks, then range/constraint checks.
4. **Use custom `ErrorCode`** when you need front-end-specific error mapping.
5. **Keep DTOs focused** — one DTO per endpoint for clean validation.
6. **Configure `AllowedContentTypes`** in `appsettings.json` — it's required and fails fast at startup if empty.
7. **Use `DateTimeModelBinder` and `JsonDateTimeInputFormatter`** together for consistent DateTime parsing across query strings and JSON bodies.
