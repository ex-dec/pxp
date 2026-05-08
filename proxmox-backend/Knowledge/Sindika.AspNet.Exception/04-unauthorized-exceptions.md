# Unauthorized Exceptions (HTTP 401)

Unauthorized exceptions indicate that the request requires user authentication. These exceptions cover various authentication and token-related failures.

## Namespace

```csharp
using Sindika.AspNet.Exceptions.Unauthorized;
```

---

## UnauthorizedException (Base Class)

The base class for all 401 Unauthorized exceptions.

### Definition

```csharp
namespace Sindika.AspNet.Exceptions.Unauthorized
{
    public class UnauthorizedException : BaseException
    {
        public UnauthorizedException(string code, string description, string message = "")
            : base(HttpStatusCode.Unauthorized, code, description, message)
        {
        }
    }
}
```

### Usage

```csharp
// For custom unauthorized scenarios
throw new UnauthorizedException("ERR-AUTH-CUSTOM", "Custom authentication error", "Additional details");
```

---

## Authentication Exceptions

### AuthenticationFailedException

Thrown when general authentication fails.

| Property        | Value                                    |
| --------------- | ---------------------------------------- |
| **Error Code**  | `ERR-AUTH-001`                           |
| **Message**     | Authentication failed. Please try again. |
| **HTTP Status** | 401 Unauthorized                         |

```csharp
public class AuthenticationFailedException : UnauthorizedException
{
    public AuthenticationFailedException()
        : base("ERR-AUTH-001", "Authentication failed. Please try again.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task<User> AuthenticateAsync(string username, string password)
{
    var user = await _userRepository.FindByUsernameAsync(username);
    if (user == null || !VerifyPassword(password, user.PasswordHash))
    {
        throw new AuthenticationFailedException();
    }
    return user;
}
```

---

### InvalidCredentialException

Thrown when credentials (username/password) are invalid.

| Property        | Value                |
| --------------- | -------------------- |
| **Error Code**  | `ERR-AUTH-002`       |
| **Description** | Invalid credentials. |
| **HTTP Status** | 401 Unauthorized     |

```csharp
public class InvalidCredentialException : UnauthorizedException
{
    public InvalidCredentialException(string message)
        : base("ERR-AUTH-002", "Invalid credentials.", message)
    {
    }
}
```

**When to Use:**

```csharp
public async Task<TokenResponse> LoginAsync(LoginRequest request)
{
    var user = await _userRepository.FindByEmailAsync(request.Email);
    if (user == null)
    {
        throw new InvalidCredentialException("User not found with the provided email");
    }

    if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
    {
        throw new InvalidCredentialException("Incorrect password");
    }

    return GenerateTokens(user);
}
```

---

### AuthenticationProviderUnavailableException

Thrown when the authentication provider is not available.

| Property        | Value                                   |
| --------------- | --------------------------------------- |
| **Error Code**  | `ERR-AUTH-015`                          |
| **Message**     | Authentication provider is unavailable. |
| **HTTP Status** | 401 Unauthorized                        |

```csharp
public class AuthenticationProviderUnavailableException : UnauthorizedException
{
    public AuthenticationProviderUnavailableException()
        : base("ERR-AUTH-015", "Authentication provider is unavailable.")
    {
    }
}
```

---

## Token-Related Exceptions

### TokenNotProvidedException

Thrown when no authentication token is provided in the request.

| Property        | Value                             |
| --------------- | --------------------------------- |
| **Error Code**  | `ERR-AUTH-006`                    |
| **Message**     | No authentication token provided. |
| **HTTP Status** | 401 Unauthorized                  |

```csharp
public class TokenNotProvidedException : UnauthorizedException
{
    public TokenNotProvidedException()
        : base("ERR-AUTH-006", "No authentication token provided.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task ValidateAuthHeader(HttpContext context)
{
    var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
    if (string.IsNullOrEmpty(authHeader))
    {
        throw new TokenNotProvidedException();
    }
}
```

---

### InvalidTokenException

Thrown when the token format is invalid.

| Property        | Value                 |
| --------------- | --------------------- |
| **Error Code**  | `ERR-AUTH-005`        |
| **Message**     | Invalid token format. |
| **HTTP Status** | 401 Unauthorized      |

```csharp
public class InvalidTokenException : UnauthorizedException
{
    public InvalidTokenException()
        : base("ERR-AUTH-005", "Invalid token format.")
    {
    }
}
```

---

### AccessTokenExpiredException

Thrown when the access token has expired.

| Property        | Value                                          |
| --------------- | ---------------------------------------------- |
| **Error Code**  | `ERR-AUTH-003`                                 |
| **Message**     | Your session has expired. Please log in again. |
| **HTTP Status** | 401 Unauthorized                               |

```csharp
public class AccessTokenExpiredException : UnauthorizedException
{
    public AccessTokenExpiredException()
        : base("ERR-AUTH-003", "Your session has expired. Please log in again.")
    {
    }
}
```

**When to Use:**

```csharp
public ClaimsPrincipal ValidateToken(string token)
{
    var tokenHandler = new JwtSecurityTokenHandler();
    try
    {
        return tokenHandler.ValidateToken(token, _validationParams, out _);
    }
    catch (SecurityTokenExpiredException)
    {
        throw new AccessTokenExpiredException();
    }
}
```

---

### AccessTokenInvalidException

Thrown when the access token is invalid.

| Property        | Value                                                                                                    |
| --------------- | -------------------------------------------------------------------------------------------------------- |
| **Error Code**  | `ERR-AUTH-006`                                                                                           |
| **Message**     | Invalid token: The provided authentication token is invalid. Please request a new token or log in again. |
| **HTTP Status** | 401 Unauthorized                                                                                         |

```csharp
public class AccessTokenInvalidException : UnauthorizedException
{
    public AccessTokenInvalidException()
        : base("ERR-AUTH-006",
               "Invalid token: The provided authentication token is invalid. Please request a new token or log in again.")
    {
    }
}
```

---

### AccessTokenNotYetValidException

Thrown when the token is not yet valid (nbf claim).

| Property        | Value                   |
| --------------- | ----------------------- |
| **Error Code**  | `ERR-AUTH-009`          |
| **Message**     | Token is not yet valid. |
| **HTTP Status** | 401 Unauthorized        |

```csharp
public class AccessTokenNotYetValidException : UnauthorizedException
{
    public AccessTokenNotYetValidException()
        : base("ERR-AUTH-009", "Token is not yet valid.")
    {
    }
}
```

---

### AccessTokenDecryptionFailedException

Thrown when token decryption fails.

| Property        | Value                                                                |
| --------------- | -------------------------------------------------------------------- |
| **Error Code**  | `ERR-AUTH-010`                                                       |
| **Message**     | Token decryption failed: Unable to decrypt the authentication token. |
| **HTTP Status** | 401 Unauthorized                                                     |

```csharp
public class AccessTokenDecryptionFailedException : UnauthorizedException
{
    public AccessTokenDecryptionFailedException()
        : base("ERR-AUTH-010",
               "Token decryption failed: Unable to decrypt the authentication token.")
    {
    }
}
```

---

### AccessTokenInvalidAudienceException

Thrown when the token audience is invalid.

| Property        | Value                                                                  |
| --------------- | ---------------------------------------------------------------------- |
| **Error Code**  | `ERR-AUTH-011`                                                         |
| **Message**     | Invalid token audience: The token was not issued for this application. |
| **HTTP Status** | 401 Unauthorized                                                       |

```csharp
public class AccessTokenInvalidAudienceException : UnauthorizedException
{
    public AccessTokenInvalidAudienceException()
        : base("ERR-AUTH-011",
               "Invalid token audience: The token was not issued for this application.")
    {
    }
}
```

---

### AccessTokenInvalidIssuerException

Thrown when the token issuer is invalid.

| Property        | Value                                                                  |
| --------------- | ---------------------------------------------------------------------- |
| **Error Code**  | `ERR-AUTH-012`                                                         |
| **Message**     | Invalid token issuer: The token was not issued by a trusted authority. |
| **HTTP Status** | 401 Unauthorized                                                       |

```csharp
public class AccessTokenInvalidIssuerException : UnauthorizedException
{
    public AccessTokenInvalidIssuerException()
        : base("ERR-AUTH-012",
               "Invalid token issuer: The token was not issued by a trusted authority.")
    {
    }
}
```

---

### AccessTokenReplayDetectedException

Thrown when token replay is detected.

| Property        | Value                                                                         |
| --------------- | ----------------------------------------------------------------------------- |
| **Error Code**  | `ERR-AUTH-014`                                                                |
| **Message**     | Token replay detected: This token has already been used and cannot be reused. |
| **HTTP Status** | 401 Unauthorized                                                              |

```csharp
public class AccessTokenReplayDetectedException : UnauthorizedException
{
    public AccessTokenReplayDetectedException()
        : base("ERR-AUTH-014",
               "Token replay detected: This token has already been used and cannot be reused.")
    {
    }
}
```

---

### TokenSignatureInvalidException

Thrown when the token signature is invalid.

| Property        | Value                    |
| --------------- | ------------------------ |
| **Error Code**  | `ERR-AUTH-008`           |
| **Message**     | Invalid token signature. |
| **HTTP Status** | 401 Unauthorized         |

```csharp
public class TokenSignatureInvalidException : UnauthorizedException
{
    public TokenSignatureInvalidException()
        : base("ERR-AUTH-008", "Invalid token signature.")
    {
    }
}
```

---

### RefreshTokenExpiredException

Thrown when the refresh token has expired.

| Property        | Value                                                  |
| --------------- | ------------------------------------------------------ |
| **Error Code**  | `ERR-AUTH-004`                                         |
| **Message**     | Your session refresh has expired. Please log in again. |
| **HTTP Status** | 401 Unauthorized                                       |

```csharp
public class RefreshTokenExpiredException : UnauthorizedException
{
    public RefreshTokenExpiredException()
        : base("ERR-AUTH-004", "Your session refresh has expired. Please log in again.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task<TokenResponse> RefreshTokenAsync(string refreshToken)
{
    var storedToken = await _tokenRepository.FindAsync(refreshToken);

    if (storedToken == null || storedToken.ExpiresAt < DateTime.UtcNow)
    {
        throw new RefreshTokenExpiredException();
    }

    return await GenerateNewTokensAsync(storedToken.UserId);
}
```

---

## Session Exceptions

### SessionExpiredException

Thrown when the user session has expired.

| Property        | Value                     |
| --------------- | ------------------------- |
| **Error Code**  | `ERR-AUTH-013`            |
| **Message**     | Your session has expired. |
| **HTTP Status** | 401 Unauthorized          |

```csharp
public class SessionExpiredException : UnauthorizedException
{
    public SessionExpiredException()
        : base("ERR-AUTH-013", "Your session has expired.")
    {
    }
}
```

---

## Account Status Exceptions

### UserAccountDeactivatedException

Thrown when the user account has been deactivated.

| Property        | Value                              |
| --------------- | ---------------------------------- |
| **Error Code**  | `ERR-AUTH-020`                     |
| **Message**     | Your account has been deactivated. |
| **HTTP Status** | 401 Unauthorized                   |

```csharp
public class UserAccountDeactivatedException : UnauthorizedException
{
    public UserAccountDeactivatedException()
        : base("ERR-AUTH-020", "Your account has been deactivated.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task<User> GetAuthenticatedUserAsync(ClaimsPrincipal principal)
{
    var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var user = await _userRepository.FindByIdAsync(userId);

    if (user == null || !user.IsActive)
    {
        throw new UserAccountDeactivatedException();
    }

    return user;
}
```

---

## Access Attempt Exceptions

### UnauthorizedAccessAttemptException

Thrown when an unauthorized access attempt is detected.

| Property        | Value                                 |
| --------------- | ------------------------------------- |
| **Error Code**  | `ERR-AUTH-007`                        |
| **Message**     | Unauthorized access attempt detected. |
| **HTTP Status** | 401 Unauthorized                      |

```csharp
public class UnauthorizedAccessAttemptException : UnauthorizedException
{
    public UnauthorizedAccessAttemptException()
        : base("ERR-AUTH-007", "Unauthorized access attempt detected.")
    {
    }
}
```

---

### UnauthorizedDeviceException

Thrown when access from an unauthorized device is detected.

| Property        | Value                         |
| --------------- | ----------------------------- |
| **Error Code**  | `ERR-AUTH-016`                |
| **Message**     | Unauthorized device detected. |
| **HTTP Status** | 401 Unauthorized              |

```csharp
public class UnauthorizedDeviceException : UnauthorizedException
{
    public UnauthorizedDeviceException()
        : base("ERR-AUTH-016", "Unauthorized device detected.")
    {
    }
}
```

---

### UnauthorizedIPAddressException

Thrown when access from an unauthorized IP address is detected.

| Property        | Value                             |
| --------------- | --------------------------------- |
| **Error Code**  | `ERR-AUTH-017`                    |
| **Message**     | Unauthorized IP address detected. |
| **HTTP Status** | 401 Unauthorized                  |

```csharp
public class UnauthorizedIPAddressException : UnauthorizedException
{
    public UnauthorizedIPAddressException()
        : base("ERR-AUTH-017", "Unauthorized IP address detected.")
    {
    }
}
```

**When to Use:**

```csharp
public async Task ValidateIPWhitelist(HttpContext context, User user)
{
    var clientIP = context.Connection.RemoteIpAddress?.ToString();

    if (!await _securityService.IsIPAllowedAsync(user.Id, clientIP))
    {
        throw new UnauthorizedIPAddressException();
    }
}
```

---

## Error Code Summary

| Error Code     | Exception Class                                             | Description                    |
| -------------- | ----------------------------------------------------------- | ------------------------------ |
| `ERR-AUTH-001` | `AuthenticationFailedException`                             | General authentication failure |
| `ERR-AUTH-002` | `InvalidCredentialException`                                | Invalid username/password      |
| `ERR-AUTH-003` | `AccessTokenExpiredException`                               | Access token expired           |
| `ERR-AUTH-004` | `RefreshTokenExpiredException`                              | Refresh token expired          |
| `ERR-AUTH-005` | `InvalidTokenException`                                     | Invalid token format           |
| `ERR-AUTH-006` | `TokenNotProvidedException` / `AccessTokenInvalidException` | No token or invalid token      |
| `ERR-AUTH-007` | `UnauthorizedAccessAttemptException`                        | Unauthorized access attempt    |
| `ERR-AUTH-008` | `TokenSignatureInvalidException`                            | Invalid token signature        |
| `ERR-AUTH-009` | `AccessTokenNotYetValidException`                           | Token not yet valid            |
| `ERR-AUTH-010` | `AccessTokenDecryptionFailedException`                      | Token decryption failed        |
| `ERR-AUTH-011` | `AccessTokenInvalidAudienceException`                       | Invalid token audience         |
| `ERR-AUTH-012` | `AccessTokenInvalidIssuerException`                         | Invalid token issuer           |
| `ERR-AUTH-013` | `SessionExpiredException`                                   | Session expired                |
| `ERR-AUTH-014` | `AccessTokenReplayDetectedException`                        | Token replay detected          |
| `ERR-AUTH-015` | `AuthenticationProviderUnavailableException`                | Auth provider unavailable      |
| `ERR-AUTH-016` | `UnauthorizedDeviceException`                               | Unauthorized device            |
| `ERR-AUTH-017` | `UnauthorizedIPAddressException`                            | Unauthorized IP address        |
| `ERR-AUTH-020` | `UserAccountDeactivatedException`                           | Account deactivated            |

---

## Practical Example: JWT Authentication Service

```csharp
using Sindika.AspNet.Exceptions.Unauthorized;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;

public class JwtAuthenticationService
{
    private readonly TokenValidationParameters _validationParams;
    private readonly JwtSecurityTokenHandler _tokenHandler;

    public JwtAuthenticationService(TokenValidationParameters validationParams)
    {
        _validationParams = validationParams;
        _tokenHandler = new JwtSecurityTokenHandler();
    }

    public ClaimsPrincipal ValidateToken(string? authorizationHeader)
    {
        if (string.IsNullOrEmpty(authorizationHeader))
        {
            throw new TokenNotProvidedException();
        }

        if (!authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidTokenException();
        }

        var token = authorizationHeader.Substring("Bearer ".Length).Trim();

        try
        {
            return _tokenHandler.ValidateToken(token, _validationParams, out var validatedToken);
        }
        catch (SecurityTokenExpiredException)
        {
            throw new AccessTokenExpiredException();
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            throw new TokenSignatureInvalidException();
        }
        catch (SecurityTokenInvalidAudienceException)
        {
            throw new AccessTokenInvalidAudienceException();
        }
        catch (SecurityTokenInvalidIssuerException)
        {
            throw new AccessTokenInvalidIssuerException();
        }
        catch (SecurityTokenNotYetValidException)
        {
            throw new AccessTokenNotYetValidException();
        }
        catch (SecurityTokenReplayDetectedException)
        {
            throw new AccessTokenReplayDetectedException();
        }
        catch (SecurityTokenDecryptionFailedException)
        {
            throw new AccessTokenDecryptionFailedException();
        }
        catch (SecurityTokenException)
        {
            throw new AccessTokenInvalidException();
        }
    }
}
```
