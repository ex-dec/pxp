# Built-in Enrichers

The library ships with 11 built-in enrichers. All enrichers are in the namespace `Sindika.AspNet.Enrichment.Enrichment.Enrichers` and implement the `IEnricher` interface.

---

## Summary Table

| #   | Class                        | Config Name          | Priority | IsCritical | Output Key         | HttpContext.Items Key |
| --- | ---------------------------- | -------------------- | -------- | ---------- | ------------------ | --------------------- |
| 1   | `RequestIdEnricher`          | `RequestId`          | 1        | `false`    | `RequestId`        | `RequestId`           |
| 2   | `ClientIpEnricher`           | `ClientIp`           | 1        | `false`    | `ClientIp`         | `ClientIp`            |
| 3   | `CorrelationIdEnricher`      | `CorrelationId`      | 2        | `false`    | `CorrelationId`    | `CorrelationId`       |
| 4   | `RequestUrlEnricher`         | `RequestUrl`         | 2        | `false`    | `RequestUrl`       | `RequestUrl`          |
| 5   | `UserAgentEnricher`          | `UserAgent`          | 2        | `false`    | `UserAgent`        | `UserAgent`           |
| 6   | `RequestTimeEnricher`        | `RequestTime`        | 3        | `false`    | `RequestStartTime` | `RequestStartTime`    |
| 7   | `ClientInfoEnricher`         | `ClientInfo`         | 3        | `false`    | `ClientInfo`       | `ClientInfo`          |
| 8   | `HttpHeaderEnricher`         | `HttpHeader`         | 4        | `false`    | `HttpHeaders`      | `HttpHeaders`         |
| 9   | `QueryParameterEnricher`     | `QueryParameter`     | 4        | `false`    | `QueryParams`      | `QueryParams`         |
| 10  | `UserInformationEnricher`    | `UserInformation`    | 5        | `false`    | `UserInfo`         | _(none)_              |
| 11  | `MachineInformationEnricher` | `MachineInformation` | 6        | `false`    | `MachineInfo`      | `MachineInfo`         |

---

## 1. RequestIdEnricher

**Config Name:** `"RequestId"` · **Priority:** `1` · **IsCritical:** `false`

Generates a unique GUID for each request, useful for request tracing and log correlation.

**Constructor:**

```csharp
public RequestIdEnricher(ILogger<RequestIdEnricher> logger)
```

**Behavior:**

- Generates a new `Guid.NewGuid().ToString()` for each request.
- Stores the value in both the output dictionary and `HttpContext.Items["RequestId"]`.

**Output:**

```json
{
  "RequestId": "01d7b245-fccd-4739-be82-e84b9fc660d6"
}
```

---

## 2. ClientIpEnricher

**Config Name:** `"ClientIp"` · **Priority:** `1` · **IsCritical:** `false`

Extracts the client's IP address from the HTTP request. Supports proxy environments by checking the `X-Forwarded-For` header.

**Constructor:**

```csharp
public ClientIpEnricher(ILogger<ClientIpEnricher> logger)
```

**Behavior:**

- Uses the `HttpContextExtensions.GetClientIpAddress()` extension method.
- First checks the `X-Forwarded-For` header (first IP in a comma-separated list).
- Falls back to `HttpContext.Connection.RemoteIpAddress`.
- Defaults to `"Unknown"` if no IP can be determined.

**Output:**

```json
{
  "ClientIp": "192.168.1.100"
}
```

---

## 3. CorrelationIdEnricher

**Config Name:** `"CorrelationId"` · **Priority:** `2` · **IsCritical:** `false`

Generates or extracts a correlation ID for distributed tracing across services.

**Constructor:**

```csharp
public CorrelationIdEnricher(ILogger<CorrelationIdEnricher> logger, string correlationIdHeader = "X-Correlation-ID")
```

**Parameters:**

- `correlationIdHeader` — The header name to check for an existing correlation ID. Defaults to `"X-Correlation-ID"`.

**Behavior:**

- Checks the `X-Correlation-ID` header (or the custom header name specified in the constructor).
- If the header contains a value, it is used as the correlation ID.
- If the header is missing or empty, a new GUID is generated.
- Stores the value in both the output dictionary and `HttpContext.Items["CorrelationId"]`.

**Output:**

```json
{
  "CorrelationId": "b216b679-4749-495f-89d9-99ee1303a9c8"
}
```

---

## 4. RequestUrlEnricher

**Config Name:** `"RequestUrl"` · **Priority:** `2` · **IsCritical:** `false`

Extracts and constructs the full request URL from the HTTP request components.

**Constructor:**

```csharp
public RequestUrlEnricher(ILogger<RequestUrlEnricher> logger)
```

**Behavior:**

- Constructs the URL using: `{Scheme}://{Host}{Path}{QueryString}`.
- Stores the value in both the output dictionary and `HttpContext.Items["RequestUrl"]`.

**Output:**

```json
{
  "RequestUrl": "https://localhost:5206/api/users?page=1&size=10"
}
```

---

## 5. UserAgentEnricher

**Config Name:** `"UserAgent"` · **Priority:** `2` · **IsCritical:** `false`

Extracts the raw User-Agent header string from the HTTP request.

**Constructor:**

```csharp
public UserAgentEnricher(ILogger<UserAgentEnricher> logger)
```

**Behavior:**

- Uses the `HttpContextExtensions.GetUserAgent()` extension method.
- Falls back to `"Unknown"` if the header is missing.
- Stores the value in both the output dictionary and `HttpContext.Items["UserAgent"]`.

> **Note:** For parsed User-Agent data (OS, browser, device), use `ClientInfoEnricher` instead.

**Output:**

```json
{
  "UserAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 ..."
}
```

---

## 6. RequestTimeEnricher

**Config Name:** `"RequestTime"` · **Priority:** `3` · **IsCritical:** `false`

Records the UTC timestamp when the request started processing.

**Constructor:**

```csharp
public RequestTimeEnricher(ILogger<RequestTimeEnricher> logger)
```

**Behavior:**

- Records `DateTime.UtcNow` as the request start time.
- If `HttpContext.Items["RequestStartTime"]` already exists (e.g., set by earlier middleware), it reuses that value.
- Stores the value in both the output dictionary and `HttpContext.Items["RequestStartTime"]`.

**Output:**

```json
{
  "RequestStartTime": "2024-12-25T02:31:36.606202Z"
}
```

---

## 7. ClientInfoEnricher

**Config Name:** `"ClientInfo"` · **Priority:** `3` · **IsCritical:** `false`

Parses the User-Agent header to extract structured client information including operating system, browser, and device type.

**Constructor:**

```csharp
public ClientInfoEnricher(ILogger<ClientInfoEnricher> logger)
```

**Behavior:**

- Retrieves the `User-Agent` header from the request.
- If the header is missing or empty, returns `"Unknown"` for all fields.
- Uses the **UAParser** library (`Parser.GetDefault()`) to parse the User-Agent string.
- Returns a grouped dictionary under the `"ClientInfo"` key containing:
  - `OperatingSystem` — e.g., `"Windows 10"`
  - `Browser` — e.g., `"Chrome 131.0"`
  - `Device` — e.g., `"Other"`
  - `UserAgent` — the raw User-Agent string

**Output:**

```json
{
  "ClientInfo": {
    "OperatingSystem": "Windows 10",
    "Browser": "Chrome 131.0",
    "Device": "Other",
    "UserAgent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 ..."
  }
}
```

---

## 8. HttpHeaderEnricher

**Config Name:** `"HttpHeader"` · **Priority:** `4` · **IsCritical:** `false`

Extracts HTTP headers from the request. Can capture all headers or a specific subset.

**Constructor:**

```csharp
public HttpHeaderEnricher(ILogger<HttpHeaderEnricher> logger, IEnumerable<string>? headerKeys = null)
```

**Parameters:**

- `headerKeys` — Optional list of specific header names to capture. If `null` or empty, **all** request headers are captured.

**Behavior:**

- If `headerKeys` is provided, only headers whose key matches (case-insensitive) are captured.
- If `headerKeys` is not provided (default via DI), all request headers are captured.
- Returns a dictionary of header key-value pairs grouped under `"HttpHeaders"`.
- Stores the headers in `HttpContext.Items["HttpHeaders"]`.

**Output (all headers):**

```json
{
  "HttpHeaders": {
    "Accept": "text/html,application/xhtml+xml,...",
    "Connection": "keep-alive",
    "Host": "localhost:5206",
    "User-Agent": "Mozilla/5.0 ...",
    "Accept-Encoding": "gzip, deflate, br, zstd",
    "Accept-Language": "en-US,en;q=0.9",
    "x-token": "628074a89784267a..."
  }
}
```

---

## 9. QueryParameterEnricher

**Config Name:** `"QueryParameter"` · **Priority:** `4` · **IsCritical:** `false`

Extracts query string parameters from the URL.

**Constructor:**

```csharp
public QueryParameterEnricher(ILogger<QueryParameterEnricher> logger)
```

**Behavior:**

- Reads all query parameters from `HttpContext.Request.Query`.
- Multi-value parameters are joined with commas (e.g., `"1,2,3"`).
- Returns a dictionary of parameter key-value pairs grouped under `"QueryParams"`.
- Stores the parameters in `HttpContext.Items["QueryParams"]`.

**Output:**

```json
{
  "QueryParams": {
    "page": "1",
    "size": "10",
    "sort": "name,asc"
  }
}
```

---

## 10. UserInformationEnricher

**Config Name:** `"UserInformation"` · **Priority:** `5` · **IsCritical:** `false`

Extracts user identity and claims from the authenticated user context (JWT, cookies, etc.).

**Constructor:**

```csharp
public UserInformationEnricher(ILogger<UserInformationEnricher> logger)
```

**Behavior:**

- Reads `HttpContext.User` and `HttpContext.User.Identity`.
- If the user is not authenticated or identity is null, returns default values:
  - `IsAuthenticated = false`
  - `UserName = "Anonymous"`
  - `Claims = {}` (empty dictionary)
- If authenticated, extracts:
  - `IsAuthenticated` — `true`
  - `UserName` — from `Identity.Name`
  - `Claims` — grouped by claim type, each type maps to an array of values
- Returns a grouped dictionary under the `"UserInfo"` key.

**Output (unauthenticated):**

```json
{
  "UserInfo": {
    "IsAuthenticated": false,
    "UserName": "Anonymous",
    "Claims": {}
  }
}
```

**Output (authenticated):**

```json
{
  "UserInfo": {
    "IsAuthenticated": true,
    "UserName": "john.doe@example.com",
    "Claims": {
      "sub": ["12345"],
      "email": ["john.doe@example.com"],
      "role": ["Admin", "User"]
    }
  }
}
```

---

## 11. MachineInformationEnricher

**Config Name:** `"MachineInformation"` · **Priority:** `6` · **IsCritical:** `false`

Captures machine-specific information about the server hosting the application.

**Constructor:**

```csharp
public MachineInformationEnricher(ILogger<MachineInformationEnricher> logger)
```

**Behavior:**

- Uses **lazy caching** (`Lazy<Dictionary<string, object>>`) for static machine info that does not change across requests:
  - `MachineName` — `Environment.MachineName`
  - `OSVersion` — `Environment.OSVersion.ToString()`
  - `ProcessorCount` — `Environment.ProcessorCount`
  - `Is64BitProcess` — `Environment.Is64BitProcess`
  - `DotNetVersion` — `Environment.Version.ToString()`
- Adds per-request dynamic info:
  - `ThreadId` — `Environment.CurrentManagedThreadId`
  - `TotalMemory` — `GC.GetTotalMemory(false)`
- Returns a grouped dictionary under the `"MachineInfo"` key.
- Stores the info in `HttpContext.Items["MachineInfo"]`.

**Output:**

```json
{
  "MachineInfo": {
    "MachineName": "DESKTOP-OBNDKRQ",
    "OSVersion": "Microsoft Windows NT 10.0.22631.0",
    "ProcessorCount": 20,
    "Is64BitProcess": true,
    "DotNetVersion": "9.0.0",
    "ThreadId": 11,
    "TotalMemory": 10893520
  }
}
```

---

## Accessing Individual Enricher Data

In addition to the merged `HttpContext.Items["EnrichedData"]` dictionary, most enrichers also store their data individually in `HttpContext.Items`:

```csharp
// Access individual enricher data
var requestId = context.Items["RequestId"] as string;
var correlationId = context.Items["CorrelationId"] as string;
var clientIp = context.Items["ClientIp"] as string;
var requestUrl = context.Items["RequestUrl"] as string;
var userAgent = context.Items["UserAgent"] as string;
var requestStartTime = context.Items["RequestStartTime"] as DateTime?;
var clientInfo = context.Items["ClientInfo"] as Dictionary<string, object>;
var httpHeaders = context.Items["HttpHeaders"] as Dictionary<string, string>;
var queryParams = context.Items["QueryParams"] as Dictionary<string, string>;
var machineInfo = context.Items["MachineInfo"] as Dictionary<string, object>;

// Access all enriched data at once
var enrichedData = context.Items["EnrichedData"] as Dictionary<string, object>;
```
