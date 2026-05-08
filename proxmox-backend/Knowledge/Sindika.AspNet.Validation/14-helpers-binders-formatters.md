# Helpers, Binders, and Formatters

This document covers the utility classes that support the validation pipeline: request helpers, security regex patterns, DateTime model binding, and JSON DateTime formatting.

---

## HttpRequestHelper

**Namespace**: `Sindika.AspNet.Validation.Helper`  
**Type**: `static class`

Provides helper methods for caching and parsing HTTP request bodies with thread safety.

### Methods

#### `CacheRequestBodyAsync(HttpContext context)`

```csharp
public static async Task<string> CacheRequestBodyAsync(HttpContext context)
```

Reads the HTTP request body and caches it in `HttpContext.Items` for subsequent reads. Thread-safe via a per-request `SemaphoreSlim`.

**Behavior**:

1. Returns cached body from `HttpContext.Items["CachedRequestBody"]` if available.
2. Acquires a per-request semaphore lock.
3. Enables buffering on the request stream via `EnableBuffering()`.
4. Reads the body as UTF-8 and stores it in `HttpContext.Items`.
5. Resets the stream position to `0` for downstream middleware.

**Exceptions**: Throws `InvalidOperationException` if the body stream is not seekable.

#### `GetRequestBodyAsJsonAsync(HttpContext context)`

```csharp
public static async Task<JsonDocument> GetRequestBodyAsJsonAsync(HttpContext context)
```

Parses the cached request body into a reusable `JsonDocument`, caching the parsed result.

**Behavior**:

1. Returns cached `JsonDocument` from `HttpContext.Items["CachedJsonBody"]` if available.
2. Calls `CacheRequestBodyAsync()` to get the body string.
3. Parses the string with `JsonDocument.Parse()`.
4. Caches the `JsonDocument` in `HttpContext.Items`.

**Exceptions**:

- `ArgumentException` if the request body is empty.
- `InvalidOperationException` if the JSON is malformed.

### Usage Example

```csharp
// In a custom IValidator implementation
public async Task ValidateAsync(HttpContext context)
{
    // Get cached body string
    var body = await HttpRequestHelper.CacheRequestBodyAsync(context);

    // Get cached JSON document
    var json = await HttpRequestHelper.GetRequestBodyAsJsonAsync(context);

    // Access JSON properties
    if (json.RootElement.TryGetProperty("fieldName", out var field))
    {
        // Validate field...
    }
}
```

---

## SecurityRegexHelper

**Namespace**: `Sindika.AspNet.Validation.Helper`  
**Type**: `partial class` (uses `[GeneratedRegex]` for compile-time regex generation)

Provides 8 precompiled regular expressions for detecting common security vulnerabilities in request input.

### Available Regex Methods

| Method                    | Purpose                     | Example Matches                                                  |
| ------------------------- | --------------------------- | ---------------------------------------------------------------- |
| `SqlInjectionRegex()`     | SQL Injection detection     | `SELECT * FROM`, `OR 1=1`, `--`, `UNION`, `;`                    |
| `CommandInjectionRegex()` | Command Injection detection | `; exec`, `&& system`, `\|\| curl`, `bash`, `wget`, `powershell` |
| `PathTraversalRegex()`    | Path Traversal detection    | `../`, `..\`, `~/`, `~\`                                         |
| `ScriptTagRegex()`        | XSS script tag detection    | `<script>...</script>`                                           |
| `JavaScriptRegex()`       | XSS JavaScript protocol     | `<a href="javascript:...">`                                      |
| `EventHandlerRegex()`     | XSS event handler detection | `<img onclick="...">`, `<div onload="...">`                      |
| `HtmlTagRegex()`          | Generic HTML tag detection  | `<div>`, `<iframe>`, `<img>`                                     |
| `AlertPromptRegex()`      | XSS alert/prompt detection  | `alert(`, `prompt(`, `confirm(`                                  |

### Usage

```csharp
using Sindika.AspNet.Validation.Helper;

var input = "<script>alert('xss')</script>";

if (SecurityRegexHelper.ScriptTagRegex().IsMatch(input))
{
    // XSS detected
}

if (SecurityRegexHelper.SqlInjectionRegex().IsMatch(input))
{
    // SQL injection detected
}
```

### Performance

All regex patterns use:

- `[GeneratedRegex]` attribute for compile-time source generation
- `RegexOptions.IgnoreCase | RegexOptions.Compiled` for optimal runtime performance

---

## ValidationHelper

**Namespace**: `Sindika.AspNet.Validation.Helper`  
**Type**: `class`

Provides helper methods for data type validation against `JsonElement` values.

### Methods

#### `IsValidDataType(JsonElement fieldValue, Type? expectedType)`

```csharp
public bool IsValidDataType(JsonElement fieldValue, Type? expectedType)
```

Checks if a JSON element value matches an expected .NET type.

| Expected Type | JsonValueKind                                 | Additional Check |
| ------------- | --------------------------------------------- | ---------------- |
| `string`      | `JsonValueKind.String`                        | —                |
| `int`         | `JsonValueKind.Number`                        | `TryGetInt32()`  |
| `bool`        | `JsonValueKind.True` or `JsonValueKind.False` | —                |

Returns `false` for any other type combinations.

---

## DateTimeModelBinder

**Namespace**: `Sindika.AspNet.Validation.Binders`  
**Implements**: `IModelBinder`

Custom model binder for `DateTime` and `DateTime?` properties that enforces strict format parsing.

### Constructor

```csharp
public DateTimeModelBinder(string dateFormat = "yyyy-MM-ddTHH:mm:ss")
```

### Behavior

1. Retrieves the value from the value provider.
2. Returns `null` for missing or whitespace values.
3. Attempts `DateTime.TryParseExact()` with the specified format and `CultureInfo.InvariantCulture`.
4. On failure, adds a model error: `"The value '{value}' is not in the correct format. Use '{format}'."`.

### Registration

```csharp
builder.Services.AddControllers(options =>
{
    options.ModelBinderProviders.Insert(0, new DateTimeModelBinderProvider("yyyy-MM-ddTHH:mm:ss"));
});
```

---

## DateTimeModelBinderProvider

**Namespace**: `Sindika.AspNet.Validation.Binders`  
**Implements**: `IModelBinderProvider`

Provides `DateTimeModelBinder` for `DateTime` and `DateTime?` model types.

### Constructor

```csharp
public DateTimeModelBinderProvider(string dateFormat = "yyyy-MM-ddTHH:mm:ss")
```

### Behavior

Returns a `DateTimeModelBinder` instance only if `ModelType` is `DateTime` or `DateTime?`. Returns `null` for all other types, falling back to the default binder.

---

## JsonDateTimeInputFormatter

**Namespace**: `Sindika.AspNet.Validation.Formatters`  
**Extends**: `SystemTextJsonInputFormatter`

Custom input formatter for JSON request bodies that provides custom DateTime format error messages.

### Constructor

```csharp
public JsonDateTimeInputFormatter(JsonOptions jsonOptions, string dateFormat = "yyyy-MM-ddTHH:mm:ss")
```

### Behavior

1. Delegates to the base `SystemTextJsonInputFormatter.ReadRequestBodyAsync()`.
2. Catches `JsonException` and replaces the error message with: `"Invalid DateTime format. Use '{format}'. {details}"`.
3. Returns `InputFormatterResult.Failure()` on format errors.

### Registration

```csharp
builder.Services.AddControllers(options =>
{
    options.InputFormatters.Insert(0, new JsonDateTimeInputFormatter(
        new JsonOptions(),
        "yyyy-MM-ddTHH:mm:ss"
    ));
});
```
