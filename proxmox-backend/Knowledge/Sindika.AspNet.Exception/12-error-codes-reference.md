# Error Codes Reference

A complete reference of all error codes in the `Sindika.AspNet.Exception` library.

---

## Error Code Format

All error codes follow the pattern: `ERR-{CATEGORY}-{NUMBER}`

| Prefix       | Category                | HTTP Status |
| ------------ | ----------------------- | ----------- |
| `ERR-INP`    | Input Format Errors     | 400         |
| `ERR-STF`    | Structure Format Errors | 400         |
| `ERR-AUTH`   | Authentication Errors   | 401         |
| `ERR-FORB`   | Forbidden Errors        | 403         |
| `ERR-RES`    | Resource Errors         | 404         |
| `ERR-METHOD` | Method Not Allowed      | 405         |
| `ERR-RATE`   | Rate Limiting Errors    | 429         |
| `ERR-SRV`    | Server Errors           | 500         |
| `ERR-DB`     | Database Errors         | 500         |
| `ERR-CACH`   | Cache Errors            | 500         |
| `ERR-CONF`   | Configuration Errors    | 500         |
| `ERR-GEN`    | General Errors          | 500         |

---

## 400 Bad Request Errors

### Input Format Errors (ERR-INP)

| Code          | Exception                         | Message                                                                          |
| ------------- | --------------------------------- | -------------------------------------------------------------------------------- |
| `ERR-INP-001` | `MalformedJsonException`          | Invalid input: Expected a JSON object, but received malformed JSON.              |
| `ERR-INP-002` | `InvalidInputTypeException`       | Invalid input: Expected a string, but received a {type}.                         |
| `ERR-INP-003` | `UnsupportedContentTypeException` | Unsupported content type: Expected application/json, but received {type}.        |
| `ERR-INP-004` | `EmptyPayloadException`           | Invalid input: Expected a non-empty payload, but received an empty request body. |
| `ERR-INP-005` | `UnexpectedPayloadException`      | Unexpected payload received                                                      |

### Structure Format Errors (ERR-STF)

| Code          | Exception                        | Message                                                                            |
| ------------- | -------------------------------- | ---------------------------------------------------------------------------------- |
| `ERR-STF-001` | `InvalidDataStructureException`  | Invalid structure: The data provided does not match the expected structure.        |
| `ERR-STF-002` | `InvalidArrayStructureException` | Invalid structure: The array structure is invalid                                  |
| `ERR-STF-003` | `MissingRequiredFieldException`  | Invalid structure: The required field {field} is missing from the request payload. |
| `ERR-STF-004` | `MissingNestedObjectException`   | Invalid structure: A required nested object is missing                             |
| `ERR-STF-005` | `UnexpectedFieldException`       | Invalid structure: Unexpected field found in payload                               |

---

## 401 Unauthorized Errors

### Authentication Errors (ERR-AUTH)

| Code           | Exception                                    | Message                                                                |
| -------------- | -------------------------------------------- | ---------------------------------------------------------------------- |
| `ERR-AUTH-001` | `AuthenticationFailedException`              | Authentication failed. Please try again.                               |
| `ERR-AUTH-002` | `InvalidCredentialException`                 | Invalid credentials.                                                   |
| `ERR-AUTH-003` | `AccessTokenExpiredException`                | Your session has expired. Please log in again.                         |
| `ERR-AUTH-004` | `RefreshTokenExpiredException`               | Your session refresh has expired. Please log in again.                 |
| `ERR-AUTH-005` | `InvalidTokenException`                      | Invalid token format.                                                  |
| `ERR-AUTH-006` | `TokenNotProvidedException`                  | No authentication token provided.                                      |
| `ERR-AUTH-006` | `AccessTokenInvalidException`                | Invalid token: The provided authentication token is invalid.           |
| `ERR-AUTH-007` | `UnauthorizedAccessAttemptException`         | Unauthorized access attempt detected.                                  |
| `ERR-AUTH-008` | `TokenSignatureInvalidException`             | Invalid token signature.                                               |
| `ERR-AUTH-009` | `AccessTokenNotYetValidException`            | Token is not yet valid.                                                |
| `ERR-AUTH-010` | `AccessTokenDecryptionFailedException`       | Token decryption failed: Unable to decrypt the authentication token.   |
| `ERR-AUTH-011` | `AccessTokenInvalidAudienceException`        | Invalid token audience: The token was not issued for this application. |
| `ERR-AUTH-012` | `AccessTokenInvalidIssuerException`          | Invalid token issuer: The token was not issued by a trusted authority. |
| `ERR-AUTH-013` | `SessionExpiredException`                    | Your session has expired.                                              |
| `ERR-AUTH-014` | `AccessTokenReplayDetectedException`         | Token replay detected: This token has already been used.               |
| `ERR-AUTH-015` | `AuthenticationProviderUnavailableException` | Authentication provider is unavailable.                                |
| `ERR-AUTH-016` | `UnauthorizedDeviceException`                | Unauthorized device detected.                                          |
| `ERR-AUTH-017` | `UnauthorizedIPAddressException`             | Unauthorized IP address detected.                                      |
| `ERR-AUTH-020` | `UserAccountDeactivatedException`            | Your account has been deactivated.                                     |

---

## 403 Forbidden Errors

| Code           | Exception                          | Message                                                            |
| -------------- | ---------------------------------- | ------------------------------------------------------------------ |
| `ERR-FORB-006` | `RoleBasedAccessDeniedException`   | Your current role does not permit access to this resource.         |
| `ERR-FORB-007` | `ApplicationAccessDeniedException` | Access denied: You do not have permission to access this resource. |

---

## 404 Not Found Errors

| Code          | Exception           | Message          |
| ------------- | ------------------- | ---------------- |
| `ERR-RES-404` | `NotFoundException` | {custom message} |

---

## 429 Too Many Requests Errors

### Rate Limit Errors (ERR-RATE)

| Code           | Exception                            | Message                                                  |
| -------------- | ------------------------------------ | -------------------------------------------------------- |
| `ERR-RATE-001` | `RateLimitExceededException`         | You have made too many requests. Please try again later. |
| `ERR-RATE-002` | `RateLimitExceededEndpointException` | You have exceeded the rate limit for this endpoint.      |
| `ERR-RATE-003` | `RateLimitExceededIPException`       | Your IP address has exceeded the rate limit.             |
| `ERR-RATE-004` | `RateLimitExceededUserException`     | Your account has exceeded the rate limit.                |
| `ERR-RATE-005` | `BurstRateLimitExceededException`    | You have exceeded the allowed burst rate.                |

---

## 500 Internal Server Error

### Server Errors (ERR-SRV)

| Code          | Exception                      | Message                                                    |
| ------------- | ------------------------------ | ---------------------------------------------------------- |
| `ERR-SRV-500` | `InternalServerErrorException` | An internal server error occurred. Please try again later. |

### Configuration Errors (ERR-CONF)

| Code           | Exception                       | Message                       |
| -------------- | ------------------------------- | ----------------------------- |
| `ERR-CONF-001` | `MissingConfigurationException` | Missing or null configuration |
| `ERR-CONF-002` | `InvalidConfigurationException` | Invalid configuration format  |

### Cache Errors (ERR-CACH)

| Code           | Exception                     | Message                 |
| -------------- | ----------------------------- | ----------------------- |
| `ERR-CACH-001` | `FailedConnectCacheException` | Cache connection failed |

### Database Errors (ERR-DB)

| Code                        | Exception                                                         | Common PostgreSQL Code              |
| --------------------------- | ----------------------------------------------------------------- | ----------------------------------- |
| `ERR-DB-004`                | `PostgresErrorException`                                          | `23505` Unique constraint violation |
| `ERR-DB-005`                | `PostgresErrorException`                                          | `23503` Foreign key violation       |
| `ERR-DB-006`                | `DatabaseAuthenticationFailedException`, `PostgresErrorException` | `28P01` Invalid credentials         |
| `ERR-DB-007`                | `DatabaseInteractionFailedException`                              | -                                   |
| `ERR-DB-012`                | `QuerySyntaxErrorException`                                       | -                                   |
| `ERR-DB-020`                | `FailedConnectDatabaseException`                                  | -                                   |
| `ERR-DB-021`                | `ConnectionTimeoutException`                                      | -                                   |
| `ERR-DB-022`                | `PostgresErrorException`                                          | `3D000` Database not found          |
| `ERR-DB-023`                | `PostgresErrorException`                                          | `25001` Transaction error           |
| `ERR-DB-024`                | `PostgresErrorException`                                          | `57P01` Admin shutdown              |
| `ERR-DB-025` - `ERR-DB-093` | `PostgresErrorException`                                          | Various PostgreSQL errors           |

### General Errors (ERR-GEN)

| Code          | Exception                  | Message                    |
| ------------- | -------------------------- | -------------------------- |
| `ERR-GEN-001` | `InvalidArgumentException` | Invalid Argument Exception |

---

## PostgreSQL Error Code Mapping

### Common Constraint Violations

| PostgreSQL Code | Custom Code  | Description                    |
| --------------- | ------------ | ------------------------------ |
| `23503`         | `ERR-DB-005` | Foreign key violation          |
| `23505`         | `ERR-DB-004` | Unique constraint violation    |
| `23514`         | `ERR-DB-039` | Check constraint violation     |
| `23P01`         | `ERR-DB-074` | Exclusion constraint violation |

### Connection Errors

| PostgreSQL Code | Custom Code  | Description               |
| --------------- | ------------ | ------------------------- |
| `08000`         | `ERR-DB-044` | Connection exception      |
| `08003`         | `ERR-DB-043` | Connection does not exist |
| `08006`         | `ERR-DB-045` | Connection failure        |
| `28P01`         | `ERR-DB-006` | Authentication failed     |
| `3D000`         | `ERR-DB-022` | Database does not exist   |

### Transaction Errors

| PostgreSQL Code | Custom Code  | Description            |
| --------------- | ------------ | ---------------------- |
| `25001`         | `ERR-DB-023` | Active SQL transaction |
| `25002`         | `ERR-DB-032` | Branch transaction     |
| `40P01`         | `ERR-DB-053` | Deadlock detected      |

### Resource Errors

| PostgreSQL Code | Custom Code  | Description                  |
| --------------- | ------------ | ---------------------------- |
| `53100`         | `ERR-DB-058` | Disk full                    |
| `53400`         | `ERR-DB-042` | Configuration limit exceeded |

---

## Quick Lookup by HTTP Status

### 400 Bad Request

```
ERR-INP-001 to ERR-INP-005
ERR-STF-001 to ERR-STF-005
Application-level custom codes
```

### 401 Unauthorized

```
ERR-AUTH-001 to ERR-AUTH-020
```

### 403 Forbidden

```
ERR-FORB-006 to ERR-FORB-007
```

### 404 Not Found

```
ERR-RES-404
```

### 405 Method Not Allowed

```
ERR-METHOD-405 (suggested convention)
```

### 429 Too Many Requests

```
ERR-RATE-001 to ERR-RATE-005
```

### 500 Internal Server Error

```
ERR-SRV-500
ERR-CONF-001 to ERR-CONF-002
ERR-CACH-001
ERR-DB-004 to ERR-DB-093
ERR-GEN-001
```

---

## Using Error Codes in Your Application

### Error Response Structure

```csharp
public class ErrorResponse
{
    public string Code { get; set; }        // e.g., "ERR-AUTH-003"
    public string Message { get; set; }     // User-friendly message
    public string? TraceId { get; set; }    // For support/debugging
    public DateTime Timestamp { get; set; }
}
```

### Example API Response

```json
{
  "code": "ERR-AUTH-003",
  "message": "Your session has expired. Please log in again.",
  "traceId": "abc123def456",
  "timestamp": "2025-01-15T10:30:00Z"
}
```

### Client-Side Error Handling

```typescript
// TypeScript example
interface ErrorResponse {
  code: string;
  message: string;
  traceId?: string;
  timestamp: string;
}

function handleApiError(error: ErrorResponse): void {
  switch (error.code) {
    case "ERR-AUTH-003":
    case "ERR-AUTH-004":
    case "ERR-AUTH-013":
      // Session expired - redirect to login
      redirectToLogin();
      break;

    case "ERR-RATE-001":
    case "ERR-RATE-002":
    case "ERR-RATE-003":
    case "ERR-RATE-004":
    case "ERR-RATE-005":
      // Rate limited - show retry message
      showRetryMessage(error.message);
      break;

    case "ERR-SRV-500":
      // Server error - show generic error
      showServerErrorMessage();
      break;

    default:
      // Show the error message
      showErrorToast(error.message);
  }
}
```

---

## Error Code Best Practices

1. **Use consistent codes** - Always use library codes when they apply
2. **Create custom codes for business logic** - Use `ApplicationLevelException` for domain-specific errors
3. **Log error codes** - Essential for debugging and monitoring
4. **Monitor error rates by code** - Set up alerts for critical error codes
5. **Document custom codes** - Maintain a registry of application-specific error codes
