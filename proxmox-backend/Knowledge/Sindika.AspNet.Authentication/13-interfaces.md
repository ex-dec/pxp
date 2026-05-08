# Interfaces Reference

This document provides a complete reference for all interfaces in the library.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Interfaces;
```

---

## IAuthenticationService

Service for token validation.

```csharp
public interface IAuthenticationService
{
    /// <summary>
    /// Validate an access token
    /// </summary>
    /// <param name="accessToken">JWT access token to validate</param>
    /// <returns>True if token is valid</returns>
    Task<bool> ValidateTokenAsync(string accessToken);
}
```

### Implementation

The default `AuthenticationService` provides a placeholder implementation that returns `true`. Override this for custom validation logic:

```csharp
public class CustomAuthenticationService : IAuthenticationService
{
    private readonly IBlacklistService _blacklistService;

    public async Task<bool> ValidateTokenAsync(string accessToken)
    {
        // Check if token is blacklisted (e.g., user logged out)
        if (await _blacklistService.IsBlacklistedAsync(accessToken))
            return false;

        // Additional custom validation
        return true;
    }
}
```

---

## IAuthorizationService

Service for checking role-based access permissions.

```csharp
public interface IAuthorizationService
{
    /// <summary>
    /// Check if a role has access to a specific page and event
    /// </summary>
    /// <param name="role">Role code to check</param>
    /// <param name="page">Page code (optional)</param>
    /// <param name="evnt">Event code (optional)</param>
    /// <returns>True if access is granted</returns>
    Task<bool> HasRoleAccessAsync(string role, string? page = null, string? evnt = null);
}
```

### Usage

```csharp
public class PermissionChecker
{
    private readonly IAuthorizationService _authService;

    public async Task<bool> CanUserPerformAction(
        string roleCode,
        string pageCode,
        string eventCode)
    {
        return await _authService.HasRoleAccessAsync(
            roleCode,
            pageCode.ToUpper(),
            eventCode.ToLower());
    }
}
```

---

## IJwtService

Service for JWT token generation and validation.

```csharp
public interface IJwtService
{
    /// <summary>
    /// Health check for JWT service
    /// </summary>
    Task CheckHealthAsync();

    /// <summary>
    /// Generate a JWT token with claims
    /// </summary>
    /// <param name="claims">Claims to include in token</param>
    /// <param name="expires">Optional expiration (default: 1 hour)</param>
    /// <returns>JWT token string</returns>
    string GenerateToken(IEnumerable<Claim> claims, DateTime? expires = null);

    /// <summary>
    /// Extract user info from access token
    /// </summary>
    TUserDTO GetUserInfoAsync<TUserDTO>(string accessToken);

    /// <summary>
    /// Validate token and get ClaimsPrincipal
    /// </summary>
    /// <param name="accessToken">JWT access token</param>
    /// <returns>ClaimsPrincipal if valid</returns>
    Task<ClaimsPrincipal?> GetPrincipalFromTokenAsync(string accessToken);
}
```

### Usage

```csharp
public class AuthService
{
    private readonly IJwtService _jwtService;

    public string CreateToken(User user)
    {
        var claims = new List<Claim>
        {
            new Claim("sub", user.Id.ToString()),
            new Claim("name", user.Username),
            new Claim("email", user.Email),
            new Claim("is_super", user.IsSuper.ToString())
        };

        foreach (var role in user.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role.Code));
        }

        return _jwtService.GenerateToken(claims, DateTime.UtcNow.AddHours(8));
    }

    public async Task<ClaimsPrincipal?> ValidateToken(string token)
    {
        return await _jwtService.GetPrincipalFromTokenAsync(token);
    }
}
```

---

## IPasswordHasher

Service for password hashing and verification.

```csharp
public interface IPasswordHasher
{
    /// <summary>
    /// Provider name identifier
    /// </summary>
    string Provider { get; }

    /// <summary>
    /// Hash a plaintext password
    /// </summary>
    string Hash(string password);

    /// <summary>
    /// Check if this hasher can handle the given hash format
    /// </summary>
    bool CanHandle(string hash);

    /// <summary>
    /// Verify a password against a hash
    /// </summary>
    bool Verify(string password, string hash);

    /// <summary>
    /// Check if hash needs to be re-hashed with current settings
    /// </summary>
    bool NeedsRehash(string hash);
}
```

### Available Implementations

| Provider | Class                          | Hash Prefix  |
| -------- | ------------------------------ | ------------ |
| BCrypt   | `BCryptPasswordHasher`         | `$2`         |
| Argon2id | `Argon2IdPasswordHasher`       | `$argon2id$` |
| PBKDF2   | `Pbkdf2PasswordPasswordHasher` | `$pbkdf2$`   |

### Usage

```csharp
public class UserService
{
    private readonly IPasswordHasher _hasher;

    public async Task<User> CreateUser(CreateUserDto dto)
    {
        var user = new User
        {
            Username = dto.Username,
            PasswordHash = _hasher.Hash(dto.Password)
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public bool ValidatePassword(User user, string password)
    {
        return _hasher.Verify(password, user.PasswordHash);
    }
}
```

---

## ISSOService

Service for Single Sign-On authentication.

```csharp
public interface ISSOService
{
    /// <summary>
    /// Health check for SSO service
    /// </summary>
    Task CheckHealthAsync();

    /// <summary>
    /// Generate OAuth2 authorization URL
    /// </summary>
    /// <param name="platform">Platform identifier (web, mobile)</param>
    string GenerateAuthUrl(string platform);

    /// <summary>
    /// Generate logout URL
    /// </summary>
    /// <param name="platform">Platform identifier</param>
    string GenerateLogoutUrl(string platform);

    /// <summary>
    /// Exchange authorization code for access token
    /// </summary>
    Task<TTokenDTO> ExchangeCodeForAccessTokenAsync<TTokenDTO>(
        List<KeyValuePair<string, string>> pairs,
        string platform);

    /// <summary>
    /// Get all roles from identity provider
    /// </summary>
    Task<TRolesDTO> GetAllRolesAsync<TRolesDTO>(string token);

    /// <summary>
    /// Fetch secret from secret manager
    /// </summary>
    Task FetchSecret();
}
```

### Usage

```csharp
public class SSOController : ControllerBase
{
    private readonly ISSOService _ssoService;

    [HttpGet("login")]
    public IActionResult GetLoginUrl([FromQuery] string platform = "web")
    {
        var url = _ssoService.GenerateAuthUrl(platform);
        return Ok(new { url });
    }

    [HttpPost("callback")]
    public async Task<IActionResult> Callback(
        [FromBody] CallbackRequest request,
        [FromQuery] string platform = "web")
    {
        var pairs = new List<KeyValuePair<string, string>>
        {
            new("code", request.Code)
        };

        var tokens = await _ssoService
            .ExchangeCodeForAccessTokenAsync<TokenResponse>(pairs, platform);

        return Ok(tokens);
    }
}
```

---

## ISynchronizeCache

Service for managing role permission cache.

```csharp
public interface ISynchronizeCache
{
    /// <summary>
    /// Clear cache keys for specified roles
    /// </summary>
    /// <param name="roleCodes">Optional set of role codes. If null, clears all.</param>
    Task ClearKeys(HashSet<string>? roleCodes = null);

    /// <summary>
    /// Generate cache keys for specified roles
    /// </summary>
    /// <param name="roleCodes">Optional set of role codes. If null, generates all.</param>
    Task GenerateRoleKeys(HashSet<string>? roleCodes = null);
}
```

### Usage

```csharp
public class PermissionManagementService
{
    private readonly ISynchronizeCache _syncCache;

    public async Task RefreshAllPermissions()
    {
        await _syncCache.ClearKeys();
        await _syncCache.GenerateRoleKeys();
    }

    public async Task RefreshRolePermissions(string roleCode)
    {
        var roles = new HashSet<string> { roleCode };
        await _syncCache.ClearKeys(roles);
        await _syncCache.GenerateRoleKeys(roles);
    }
}
```

---

## IUserManagementService

Service for user management in identity providers.

```csharp
public interface IUserManagementService
{
    /// <summary>
    /// Get client credentials token
    /// </summary>
    Task<TTokenDTO> GetClientCredentials<TTokenDTO>();

    /// <summary>
    /// Reset user password
    /// </summary>
    /// <param name="token">Admin access token</param>
    /// <param name="email">User email</param>
    /// <param name="newPassword">New password</param>
    Task ResetPassword(string token, string email, string newPassword);
}
```

### Usage

```csharp
public class AdminService
{
    private readonly IUserManagementService _userMgmt;

    public async Task ResetUserPassword(string userEmail, string newPassword)
    {
        // Get admin token
        var tokenResponse = await _userMgmt.GetClientCredentials<TokenResponse>();

        // Reset password
        await _userMgmt.ResetPassword(
            tokenResponse.AccessToken,
            userEmail,
            newPassword);
    }
}
```

---

## Interface Dependencies

```
                    ┌─────────────────────┐
                    │  IPasswordHasher    │
                    └─────────────────────┘

                    ┌─────────────────────┐
        ┌───────────│   IJwtService       │───────────┐
        │           └─────────────────────┘           │
        │                     │                       │
        ▼                     ▼                       ▼
┌───────────────┐   ┌─────────────────────┐   ┌───────────────┐
│  IAuthentication   │  IAuthorizationService   │  ISSOService  │
│  Service      │   └─────────────────────┘   │               │
└───────────────┘             │               │ IUserManagement│
                              │               │   Service     │
                              ▼               └───────────────┘
                    ┌─────────────────────┐
                    │  ISynchronizeCache  │
                    └─────────────────────┘
```

## Service Lifetimes

| Interface                | Default Lifetime |
| ------------------------ | ---------------- |
| `IAuthenticationService` | Scoped           |
| `IAuthorizationService`  | Scoped           |
| `IJwtService`            | Scoped           |
| `IPasswordHasher`        | Singleton        |
| `ISSOService`            | Scoped           |
| `ISynchronizeCache`      | Scoped           |
| `IUserManagementService` | Scoped           |

## Related Documentation

- [JWT Service](05-jwt-service.md) - IJwtService details
- [Password Hashers](06-password-hashers.md) - IPasswordHasher implementations
- [SSO - Keycloak](07-sso-keycloak.md) - ISSOService implementation
- [Authorization Service](08-authorization-service.md) - IAuthorizationService details
- [Cache Synchronization](09-cache-synchronization.md) - ISynchronizeCache details
