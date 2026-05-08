# Application Level Exceptions

Application Level Exceptions provide a way to define custom business errors using a JSON-based error dictionary. This is useful for domain-specific error codes that are configured at application startup.

## Namespace

```csharp
using Sindika.AspNet.Exceptions.Application;
```

---

## ApplicationLevelException

A specialized Bad Request exception that retrieves error messages from a pre-configured JSON dictionary.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.Application
{
    /// <summary>
    /// Represents an application-specific exception that's part of Bad Request error. This error
    /// tied to error dictionary that's represented as JSON. Needs to be configured by calling Configure()
    /// method provided.
    /// </summary>
    public class ApplicationLevelException : BadRequestException
    {
        /// <summary>
        /// A dictionary to store error codes and their corresponding messages.
        /// </summary>
        private static Dictionary<string, string>? _errorDictionary = null;

        /// <summary>
        /// Initializes a new instance of the ApplicationLevelException class.
        /// </summary>
        /// <param name="code">The error code corresponding to the exception.</param>
        public ApplicationLevelException(string code) : base()
        {
            if (_errorDictionary == null)
            {
                throw new Exception("Exception is not configured yet");
            }

            try
            {
                var message = _errorDictionary[code];
                Description = message;
            }
            catch
            {
                throw new Exception($"Key {code} is not set yet in error dictionary");
            }

            Code = code;
        }

        /// <summary>
        /// Configures the error dictionary by loading data from a JSON file.
        /// </summary>
        /// <param name="dictionaryLocation">The file path of the JSON dictionary.</param>
        public static void Configure(string dictionaryLocation)
        {
            string jsonContent = File.ReadAllText(dictionaryLocation);
            var jsonObject = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonContent);
            if (jsonObject == null)
            {
                throw new Exception("Null dictionary");
            }

            _errorDictionary = jsonObject;
        }
    }
}
```

### Properties

| Property                   | Value                                                  |
| -------------------------- | ------------------------------------------------------ |
| **HTTP Status**            | 400 Bad Request (inherited from `BadRequestException`) |
| **Requires Configuration** | Yes - must call `Configure()` before use               |

---

## Setup and Configuration

### Step 1: Create the Error Dictionary JSON File

Create a JSON file that maps error codes to messages:

**`errors.json`**

```json
{
  "ERR-USER-001": "Username already exists. Please choose a different username.",
  "ERR-USER-002": "Email address is already registered.",
  "ERR-USER-003": "Password does not meet the minimum requirements.",
  "ERR-USER-004": "User registration is currently disabled.",

  "ERR-ORDER-001": "Cannot place order with empty cart.",
  "ERR-ORDER-002": "Insufficient stock for one or more items.",
  "ERR-ORDER-003": "Order total exceeds maximum allowed amount.",
  "ERR-ORDER-004": "Shipping address is not in a serviceable area.",

  "ERR-PAYMENT-001": "Payment method is not accepted.",
  "ERR-PAYMENT-002": "Card has expired.",
  "ERR-PAYMENT-003": "Insufficient funds.",
  "ERR-PAYMENT-004": "Transaction declined by issuing bank.",

  "ERR-PRODUCT-001": "Product is out of stock.",
  "ERR-PRODUCT-002": "Product has been discontinued.",
  "ERR-PRODUCT-003": "Maximum quantity per order exceeded.",

  "ERR-PROMO-001": "Promo code has expired.",
  "ERR-PROMO-002": "Promo code has already been used.",
  "ERR-PROMO-003": "Promo code is not applicable to items in cart."
}
```

### Step 2: Configure at Application Startup

**In `Program.cs`:**

```csharp
using Sindika.AspNet.Exceptions.Application;

var builder = WebApplication.CreateBuilder(args);

// Configure application-level exceptions
var errorDictionaryPath = Path.Combine(builder.Environment.ContentRootPath, "errors.json");
ApplicationLevelException.Configure(errorDictionaryPath);

var app = builder.Build();
// ...
```

### Step 3: Use in Your Code

```csharp
using Sindika.AspNet.Exceptions.Application;

public class UserService
{
    public async Task<User> RegisterUserAsync(RegisterRequest request)
    {
        // Check if username exists
        if (await _userRepository.UsernameExistsAsync(request.Username))
        {
            throw new ApplicationLevelException("ERR-USER-001");
            // Error message from dictionary: "Username already exists. Please choose a different username."
        }

        // Check if email is already registered
        if (await _userRepository.EmailExistsAsync(request.Email))
        {
            throw new ApplicationLevelException("ERR-USER-002");
        }

        // Validate password
        if (!IsPasswordValid(request.Password))
        {
            throw new ApplicationLevelException("ERR-USER-003");
        }

        return await _userRepository.CreateAsync(request);
    }
}
```

---

## ApplicationLevelExceptionUnsafe

A variant that bypasses error dictionary validation. Useful for dynamic error messages or when you need to throw errors without pre-configuring them.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.Application
{
    /// <summary>
    /// Variant of ApplicationLevelException that bypass error dictionary checking.
    /// </summary>
    public class ApplicationLevelExceptionUnsafe : BadRequestException
    {
        public ApplicationLevelExceptionUnsafe(string code, string message) : base()
        {
            Description = message;
            Code = code;
        }
    }
}
```

### When to Use

Use `ApplicationLevelExceptionUnsafe` when:

- You need to throw errors dynamically without pre-configuration
- Error messages need to include runtime values
- You're prototyping and don't want to maintain an error dictionary yet

```csharp
using Sindika.AspNet.Exceptions.Application;

public class OrderService
{
    public async Task CreateOrderAsync(CreateOrderRequest request)
    {
        var outOfStockItems = await GetOutOfStockItemsAsync(request.Items);

        if (outOfStockItems.Any())
        {
            // Dynamic message with specific product names
            var itemNames = string.Join(", ", outOfStockItems.Select(i => i.Name));
            throw new ApplicationLevelExceptionUnsafe(
                "ERR-ORDER-002",
                $"Insufficient stock for: {itemNames}");
        }
    }
}
```

---

## Comparison

| Feature                    | `ApplicationLevelException` | `ApplicationLevelExceptionUnsafe` |
| -------------------------- | --------------------------- | --------------------------------- |
| **Requires Configuration** | Yes                         | No                                |
| **Message Source**         | JSON dictionary             | Constructor parameter             |
| **Message Consistency**    | Guaranteed consistent       | Developer's responsibility        |
| **Dynamic Messages**       | No                          | Yes                               |
| **Production Recommended** | Yes                         | For edge cases                    |

---

## Best Practices

### 1. Organize Error Codes by Domain

```json
{
  "ERR-AUTH-xxx": "Authentication errors",
  "ERR-USER-xxx": "User management errors",
  "ERR-ORDER-xxx": "Order processing errors",
  "ERR-PAYMENT-xxx": "Payment errors",
  "ERR-PRODUCT-xxx": "Product catalog errors"
}
```

### 2. Create Error Code Constants

```csharp
public static class AppErrorCodes
{
    // User errors
    public const string UsernameTaken = "ERR-USER-001";
    public const string EmailRegistered = "ERR-USER-002";
    public const string WeakPassword = "ERR-USER-003";

    // Order errors
    public const string EmptyCart = "ERR-ORDER-001";
    public const string InsufficientStock = "ERR-ORDER-002";
    public const string OrderTotalExceeded = "ERR-ORDER-003";

    // Payment errors
    public const string PaymentDeclined = "ERR-PAYMENT-001";
    public const string CardExpired = "ERR-PAYMENT-002";
}

// Usage
throw new ApplicationLevelException(AppErrorCodes.UsernameTaken);
```

### 3. Environment-Specific Error Files

```csharp
var environment = builder.Environment.EnvironmentName;
var errorDictionaryPath = Path.Combine(
    builder.Environment.ContentRootPath,
    $"errors.{environment}.json");

if (!File.Exists(errorDictionaryPath))
{
    errorDictionaryPath = Path.Combine(
        builder.Environment.ContentRootPath,
        "errors.json");
}

ApplicationLevelException.Configure(errorDictionaryPath);
```

### 4. Validate at Startup

```csharp
public class ErrorDictionaryValidator
{
    public static void ValidateAllErrorCodes()
    {
        var errorCodeType = typeof(AppErrorCodes);
        var fields = errorCodeType.GetFields(BindingFlags.Public | BindingFlags.Static);

        foreach (var field in fields)
        {
            var code = (string)field.GetValue(null)!;

            try
            {
                // This will throw if code is not in dictionary
                _ = new ApplicationLevelException(code);
            }
            catch
            {
                throw new Exception($"Error code '{code}' is not defined in error dictionary");
            }
        }
    }
}
```

### 5. Logging Considerations

```csharp
public class ExceptionHandler
{
    public void HandleApplicationException(ApplicationLevelException ex)
    {
        // Log the error code for tracking
        _logger.LogWarning(
            "Application error: Code={Code}, Description={Description}",
            ex.Code,
            ex.Description);

        // For metrics/monitoring
        _metrics.IncrementCounter("application_errors", new[] { ("code", ex.Code) });
    }
}
```

---

## Complete Example: E-Commerce Validation

**errors.json:**

```json
{
  "ERR-CART-001": "Cart is empty. Please add items before checkout.",
  "ERR-CART-002": "Cart has expired. Please refresh and try again.",
  "ERR-CART-003": "Maximum cart size exceeded. Please remove some items.",

  "ERR-CHECKOUT-001": "No shipping address selected.",
  "ERR-CHECKOUT-002": "No payment method selected.",
  "ERR-CHECKOUT-003": "Cannot ship to the selected address.",

  "ERR-INVENTORY-001": "Item is no longer available.",
  "ERR-INVENTORY-002": "Requested quantity exceeds available stock.",
  "ERR-INVENTORY-003": "Item has been removed from catalog."
}
```

**CheckoutService.cs:**

```csharp
using Sindika.AspNet.Exceptions.Application;

public class CheckoutService
{
    public async Task<Order> ProcessCheckoutAsync(CheckoutRequest request)
    {
        var cart = await _cartService.GetCartAsync(request.CartId);

        // Validate cart
        if (!cart.Items.Any())
        {
            throw new ApplicationLevelException("ERR-CART-001");
        }

        if (cart.ExpiresAt < DateTime.UtcNow)
        {
            throw new ApplicationLevelException("ERR-CART-002");
        }

        // Validate shipping
        if (request.ShippingAddressId == null)
        {
            throw new ApplicationLevelException("ERR-CHECKOUT-001");
        }

        var address = await _addressService.GetAsync(request.ShippingAddressId.Value);
        if (!await _shippingService.CanShipToAsync(address))
        {
            throw new ApplicationLevelException("ERR-CHECKOUT-003");
        }

        // Validate payment
        if (request.PaymentMethodId == null)
        {
            throw new ApplicationLevelException("ERR-CHECKOUT-002");
        }

        // Validate inventory
        foreach (var item in cart.Items)
        {
            var stock = await _inventoryService.GetStockAsync(item.ProductId);

            if (stock == null || !stock.IsAvailable)
            {
                throw new ApplicationLevelExceptionUnsafe(
                    "ERR-INVENTORY-001",
                    $"'{item.ProductName}' is no longer available.");
            }

            if (stock.Quantity < item.Quantity)
            {
                throw new ApplicationLevelExceptionUnsafe(
                    "ERR-INVENTORY-002",
                    $"Only {stock.Quantity} units of '{item.ProductName}' available.");
            }
        }

        return await _orderService.CreateOrderFromCartAsync(cart, request);
    }
}
```
