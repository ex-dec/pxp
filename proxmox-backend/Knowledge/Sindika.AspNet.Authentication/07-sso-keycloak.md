# SSO - Keycloak Integration

The library provides integration with Keycloak for Single Sign-On (SSO) authentication.

## Namespace

```csharp
using Sindika.AspNet.Authentication.Interfaces;
using Sindika.AspNet.Authentication.Services;
using sindika.aspnet.authentication.DTOs;
```

## Interfaces

### ISSOService

```csharp
public interface ISSOService
{
    /// <summary>
    /// Health check for SSO service
    /// </summary>
    Task CheckHealthAsync();

    /// <summary>
    /// Generate OAuth2 authorization URL for login
    /// </summary>
    string GenerateAuthUrl(string platform);

    /// <summary>
    /// Generate logout URL
    /// </summary>
    string GenerateLogoutUrl(string platform);

    /// <summary>
    /// Exchange authorization code for access token
    /// </summary>
    Task<TTokenDTO> ExchangeCodeForAccessTokenAsync<TTokenDTO>(
        List<KeyValuePair<string, string>> pairs,
        string platform);

    /// <summary>
    /// Get all roles from Keycloak
    /// </summary>
    Task<TRolesDTO> GetAllRolesAsync<TRolesDTO>(string token);

    /// <summary>
    /// Fetch secret from secret manager
    /// </summary>
    Task FetchSecret();
}
```

### IUserManagementService

```csharp
public interface IUserManagementService
{
    /// <summary>
    /// Get client credentials token
    /// </summary>
    Task<TTokenDTO> GetClientCredentials<TTokenDTO>();

    /// <summary>
    /// Reset user password in Keycloak
    /// </summary>
    Task ResetPassword(string token, string email, string newPassword);
}
```

## Configuration

Add the following to your `appsettings.json`:

```json
{
  "SSOAuth": {
    "Provider": "Keycloak",
    "Keycloak": {
      "BaseUrl": "https://auth.yourcompany.com",
      "Realm": "your-realm",
      "ClientId": "your-client-id",
      "ClientUuid": "client-uuid-from-keycloak",
      "ClientSecret": "your-client-secret",
      "RedirectUri": {
        "web": {
          "Login": "https://app.yourcompany.com/auth/callback",
          "Logout": "https://app.yourcompany.com/logout"
        },
        "mobile": {
          "Login": "yourapp://auth/callback",
          "Logout": "yourapp://logout"
        }
      },
      "SecretManager": {
        "Provider": "AWSSecretsManager",
        "SecretName": "keycloak/client-secret",
        "Region": "ap-southeast-1"
      }
    }
  }
}
```

### Configuration Options

| Setting         | Required | Description                             |
| --------------- | -------- | --------------------------------------- |
| `Provider`      | Yes      | Must be "Keycloak"                      |
| `BaseUrl`       | Yes      | Keycloak server URL                     |
| `Realm`         | Yes      | Keycloak realm name                     |
| `ClientId`      | Yes      | OAuth2 client ID                        |
| `ClientUuid`    | Yes      | Keycloak client UUID (for admin API)    |
| `ClientSecret`  | No\*     | Client secret (\* or use SecretManager) |
| `RedirectUri`   | Yes      | Platform-specific redirect URIs         |
| `SecretManager` | No       | Secret manager configuration            |

## Service Registration

```csharp
// In Program.cs
builder.Services.AddSSOAuthentications(builder.Configuration);
```

This registers:

- `SecretManager<KeycloakSecret>` - For secret management
- `ISSOService` → `KeycloakAuthService`
- `IUserManagementService` → `KeycloakAuthService`

## OAuth2 Authorization Code Flow

### Step 1: Generate Authorization URL

```csharp
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ISSOService _ssoService;

    public AuthController(ISSOService ssoService)
    {
        _ssoService = ssoService;
    }

    [HttpGet("login")]
    [PublicScope]
    public IActionResult GetLoginUrl([FromQuery] string platform = "web")
    {
        try
        {
            var authUrl = _ssoService.GenerateAuthUrl(platform);
            return Ok(new { url = authUrl });
        }
        catch (BadRequestException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
```

**Generated URL format:**

```
https://auth.yourcompany.com/realms/your-realm/protocol/openid-connect/auth
  ?client_id=your-client-id
  &response_type=code
  &scope=openid
  &redirect_uri=https://app.yourcompany.com/auth/callback
```

### Step 2: Exchange Code for Token

```csharp
public class TokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = string.Empty;

    [JsonPropertyName("expires_in")]
    public int ExpiresIn { get; set; }

    [JsonPropertyName("token_type")]
    public string TokenType { get; set; } = string.Empty;
}

[HttpPost("callback")]
[PublicScope]
public async Task<IActionResult> HandleCallback(
    [FromBody] CallbackRequest request,
    [FromQuery] string platform = "web")
{
    var pairs = new List<KeyValuePair<string, string>>
    {
        new("code", request.Code)
    };

    var tokenResponse = await _ssoService.ExchangeCodeForAccessTokenAsync<TokenResponse>(
        pairs,
        platform);

    return Ok(tokenResponse);
}
```

### Step 3: Generate Logout URL

```csharp
[HttpGet("logout")]
[ProtectedScope]
public IActionResult GetLogoutUrl([FromQuery] string platform = "web")
{
    var logoutUrl = _ssoService.GenerateLogoutUrl(platform);
    return Ok(new { url = logoutUrl });
}
```

**Generated URL format:**

```
https://auth.yourcompany.com/realms/your-realm/protocol/openid-connect/logout
  ?post_logout_redirect_uri=https://app.yourcompany.com/logout
  &client_id=your-client-id
```

## Client Credentials Flow

For service-to-service authentication:

```csharp
[HttpGet("service-token")]
[PrivateScope]
[Event("view")]
public async Task<IActionResult> GetServiceToken()
{
    var userMgmt = (IUserManagementService)_ssoService;
    var token = await userMgmt.GetClientCredentials<TokenResponse>();

    return Ok(new { access_token = token.AccessToken });
}
```

## User Management

### Reset Password

```csharp
[HttpPost("reset-password")]
[PrivateScope]
[Event("update")]
public async Task<IActionResult> ResetUserPassword([FromBody] ResetPasswordRequest request)
{
    var userMgmt = (IUserManagementService)_ssoService;

    // Get admin token via client credentials
    var adminToken = await userMgmt.GetClientCredentials<TokenResponse>();

    // Reset user's password in Keycloak
    await userMgmt.ResetPassword(
        adminToken.AccessToken,
        request.Email,
        request.NewPassword);

    return Ok(new { message = "Password reset successfully" });
}
```

> [!WARNING]
> The client must have `manage-users` role in Keycloak to reset passwords.

## Get All Roles

Retrieve all client roles from Keycloak:

```csharp
public class KeycloakRole
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

[HttpGet("roles")]
[PrivateScope]
[Event("view")]
public async Task<IActionResult> GetAllRoles()
{
    var userMgmt = (IUserManagementService)_ssoService;
    var token = await userMgmt.GetClientCredentials<TokenResponse>();

    var roles = await _ssoService.GetAllRolesAsync<List<KeycloakRole>>(
        token.AccessToken);

    return Ok(roles);
}
```

## Secret Management

The service supports automatic secret fetching from external secret managers:

```csharp
// In startup or health check
await _ssoService.FetchSecret();
```

### KeycloakSecret DTO

```csharp
public class KeycloakSecret : ISecrets
{
    public string ClientSecret { get; set; } = string.Empty;

    public void Validate()
    {
        if (string.IsNullOrEmpty(ClientSecret))
            throw new ArgumentException("ClientSecret cannot be empty");
    }

    public void FromDictionary(IDictionary<string, object> dictionary)
    {
        if (dictionary.TryGetValue(nameof(ClientSecret), out var clientSecretObj))
        {
            ClientSecret = Convert.ToString(clientSecretObj) ?? string.Empty;
        }
    }
}
```

### Configuration with Secret Manager

```json
{
  "SSOAuth": {
    "Keycloak": {
      "SecretManager": {
        "Provider": "AWSSecretsManager",
        "SecretName": "prod/keycloak/client-secret",
        "Region": "ap-southeast-1"
      }
    }
  }
}
```

If no SecretManager is configured, the service falls back to `ClientSecret` from appsettings.

## KeycloakUserDto

DTO for parsing Keycloak user information:

```csharp
public class KeycloakUserDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("firstName")]
    public string FirstName { get; set; } = string.Empty;

    [JsonPropertyName("lastName")]
    public string LastName { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("emailVerified")]
    public bool EmailVerified { get; set; }

    [JsonPropertyName("createdTimestamp")]
    public long CreatedTimestamp { get; set; }

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; }

    [JsonPropertyName("totp")]
    public bool Totp { get; set; }

    [JsonPropertyName("disableableCredentialTypes")]
    public List<string> DisableableCredentialTypes { get; set; } = new();

    [JsonPropertyName("requiredActions")]
    public List<string> RequiredActions { get; set; } = new();

    [JsonPropertyName("notBefore")]
    public long NotBefore { get; set; }

    [JsonPropertyName("access")]
    public KeycloakUserAccessDto Access { get; set; } = new();
}

public class KeycloakUserAccessDto
{
    [JsonPropertyName("manageGroupMembership")]
    public bool ManageGroupMembership { get; set; }

    [JsonPropertyName("view")]
    public bool View { get; set; }

    [JsonPropertyName("mapRoles")]
    public bool MapRoles { get; set; }

    [JsonPropertyName("impersonate")]
    public bool Impersonate { get; set; }

    [JsonPropertyName("manage")]
    public bool Manage { get; set; }
}
```

## Complete SSO Controller Example

```csharp
using Microsoft.AspNetCore.Mvc;
using Sindika.AspNet.Authentication.Attributes;
using Sindika.AspNet.Authentication.Interfaces;

[ApiController]
[Route("api/sso")]
[Page(name: "SSO Management", description: "Single Sign-On")]
public class SSOController : ControllerBase
{
    private readonly ISSOService _ssoService;
    private readonly IJwtService _jwtService;

    public SSOController(ISSOService ssoService, IJwtService jwtService)
    {
        _ssoService = ssoService;
        _jwtService = jwtService;
    }

    /// <summary>
    /// Get Keycloak login URL
    /// </summary>
    [HttpGet("login")]
    [PublicScope]
    public IActionResult GetLoginUrl([FromQuery] string platform = "web")
    {
        var url = _ssoService.GenerateAuthUrl(platform);
        return Ok(new { authorizationUrl = url });
    }

    /// <summary>
    /// Handle OAuth callback and exchange code for tokens
    /// </summary>
    [HttpPost("callback")]
    [PublicScope]
    public async Task<IActionResult> Callback(
        [FromBody] OAuthCallbackRequest request,
        [FromQuery] string platform = "web")
    {
        var pairs = new List<KeyValuePair<string, string>>
        {
            new("code", request.Code)
        };

        var keycloakTokens = await _ssoService
            .ExchangeCodeForAccessTokenAsync<TokenResponse>(pairs, platform);

        // Optionally: Create internal JWT from Keycloak token claims
        // This allows your app to use its own token format

        return Ok(new
        {
            access_token = keycloakTokens.AccessToken,
            refresh_token = keycloakTokens.RefreshToken,
            expires_in = keycloakTokens.ExpiresIn
        });
    }

    /// <summary>
    /// Get logout URL
    /// </summary>
    [HttpGet("logout")]
    [ProtectedScope]
    public IActionResult GetLogoutUrl([FromQuery] string platform = "web")
    {
        var url = _ssoService.GenerateLogoutUrl(platform);
        return Ok(new { logoutUrl = url });
    }

    /// <summary>
    /// SSO service health check
    /// </summary>
    [HttpGet("health")]
    [PublicScope]
    public async Task<IActionResult> HealthCheck()
    {
        try
        {
            await _ssoService.CheckHealthAsync();
            return Ok(new { status = "healthy" });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { status = "unhealthy", error = ex.Message });
        }
    }
}
```

## Related Documentation

- [Extensions](10-extensions.md) - AddSSOAuthentications extension
- [Configuration Reference](14-configuration.md) - Complete SSO configuration
- [Interfaces](13-interfaces.md) - ISSOService and IUserManagementService
