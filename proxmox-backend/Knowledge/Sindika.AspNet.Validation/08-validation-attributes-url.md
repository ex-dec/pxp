# Validation Attributes — URL

**Namespace**: `Sindika.AspNet.Validation.Attributes.URL`

URL validation attributes for enforcing URL format, security, structure, and domain constraints. All 9 attributes extend `System.ComponentModel.DataAnnotations.ValidationAttribute`.

> **Note**: All URL attributes allow null/empty values by default. Combine with `[Mandatory]` to enforce required fields.

---

## ValidURLFormatAttribute

Ensures the value is a valid URL with `http://` or `https://` scheme.

| Property       | Default                    | Description   |
| -------------- | -------------------------- | ------------- |
| `ErrorCode`    | `"VAL-URL-001"`            | Error code    |
| `ErrorMessage` | `"The URL must be valid."` | Error message |

**Regex**: `^https?://[a-zA-Z0-9-_.]+(?:\.[a-zA-Z]{2,})+(?:/[^ ]*)?$`

```csharp
[ValidURLFormat]
public string WebsiteUrl { get; set; }  // "https://example.com" ✓
```

---

## DomainSpecificURLAttribute

Ensures the URL belongs to a specific domain.

| Property       | Default                                           | Description           |
| -------------- | ------------------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-URL-002"`                                   | Error code            |
| `ErrorMessage` | `"The URL must belong to the domain '{domain}'."` | Dynamic error message |

**Constructor**: `DomainSpecificURLAttribute(string domain)`

```csharp
[DomainSpecificURL("example.com")]
public string ApiUrl { get; set; }  // "https://api.example.com/v1" ✓
```

---

## SecureURLAttribute

Ensures the URL uses the HTTPS scheme (secure connection).

| Property       | Default                     | Description   |
| -------------- | --------------------------- | ------------- |
| `ErrorCode`    | `"VAL-URL-003"`             | Error code    |
| `ErrorMessage` | `"The URL must use HTTPS."` | Error message |

```csharp
[SecureURL]
public string PaymentCallbackUrl { get; set; }  // "https://..." ✓, "http://..." ✗
```

---

## PortCheckURLAttribute

Validates that the URL contains a specific port number.

| Property       | Default                           | Description           |
| -------------- | --------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-URL-004"`                   | Error code            |
| `ErrorMessage` | `"The URL must use port {port}."` | Dynamic error message |

**Constructor**: `PortCheckURLAttribute(int port)`

```csharp
[PortCheckURL(8080)]
public string ServiceUrl { get; set; }  // "https://api.local:8080/health" ✓
```

---

## IPBasedURLAttribute

Ensures the URL uses an IP address instead of a domain name.

| Property       | Default                       | Description   |
| -------------- | ----------------------------- | ------------- |
| `ErrorCode`    | `"VAL-URL-005"`               | Error code    |
| `ErrorMessage` | `"The URL must be IP-based."` | Error message |

```csharp
[IPBasedURL]
public string InternalApiUrl { get; set; }  // "http://192.168.1.1:3000" ✓
```

---

## URLQueryParametersAttribute

Ensures the URL contains required query parameters.

| Property       | Default                                                           | Description           |
| -------------- | ----------------------------------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-URL-006"`                                                   | Error code            |
| `ErrorMessage` | `"The URL must contain the required query parameters: {params}."` | Dynamic error message |

**Constructor**: `URLQueryParametersAttribute(params string[] requiredParams)`

```csharp
[URLQueryParameters("token", "callback")]
public string RedirectUrl { get; set; }
// "https://example.com?token=abc&callback=https://my.app" ✓
```

---

## NoFragmentURLAttribute

Ensures the URL does not contain a fragment identifier (`#`).

| Property       | Default                                  | Description   |
| -------------- | ---------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-URL-007"`                          | Error code    |
| `ErrorMessage` | `"The URL must not contain a fragment."` | Error message |

```csharp
[NoFragmentURL]
public string ApiEndpoint { get; set; }  // "https://api.com/users" ✓, "https://api.com/#section" ✗
```

---

## URLSpecificPathAttribute

Ensures the URL contains a specific path segment.

| Property       | Default                                     | Description           |
| -------------- | ------------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-URL-008"`                             | Error code            |
| `ErrorMessage` | `"The URL must contain the path '{path}'."` | Dynamic error message |

**Constructor**: `URLSpecificPathAttribute(string path)`

```csharp
[URLSpecificPath("/api/v2")]
public string Endpoint { get; set; }  // "https://example.com/api/v2/users" ✓
```

---

## AccessibleURLAttribute

Validates that the URL is accessible (performs an HTTP request to check reachability).

| Property       | Default                        | Description   |
| -------------- | ------------------------------ | ------------- |
| `ErrorCode`    | `"VAL-URL-009"`                | Error code    |
| `ErrorMessage` | `"The URL is not accessible."` | Error message |

> **Warning**: This attribute performs an actual HTTP request during validation. Use with caution in performance-sensitive scenarios.

```csharp
[AccessibleURL]
public string WebhookUrl { get; set; }  // Will attempt to reach the URL
```

---

## Summary Table

| Attribute                     | Error Code    | Constructor Params               | Description                    |
| ----------------------------- | ------------- | -------------------------------- | ------------------------------ |
| `[ValidURLFormat]`            | `VAL-URL-001` | _(none)_                         | Valid URL format (http/https)  |
| `[DomainSpecificURL(domain)]` | `VAL-URL-002` | `string domain`                  | Must belong to specific domain |
| `[SecureURL]`                 | `VAL-URL-003` | _(none)_                         | Must use HTTPS                 |
| `[PortCheckURL(port)]`        | `VAL-URL-004` | `int port`                       | Must use specific port         |
| `[IPBasedURL]`                | `VAL-URL-005` | _(none)_                         | Must use IP (not domain)       |
| `[URLQueryParameters(...)]`   | `VAL-URL-006` | `params string[] requiredParams` | Must contain query params      |
| `[NoFragmentURL]`             | `VAL-URL-007` | _(none)_                         | No fragment identifier         |
| `[URLSpecificPath(path)]`     | `VAL-URL-008` | `string path`                    | Must contain specific path     |
| `[AccessibleURL]`             | `VAL-URL-009` | _(none)_                         | URL must be reachable          |

## Combined Usage Example

```csharp
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.URL;

public class WebhookConfigRequest
{
    [Mandatory]
    [ValidURLFormat]
    [SecureURL]
    [NoFragmentURL]
    public string CallbackUrl { get; set; } = string.Empty;

    [ValidURLFormat]
    [DomainSpecificURL("company.com")]
    [URLSpecificPath("/api")]
    public string? InternalApiUrl { get; set; }
}
```
