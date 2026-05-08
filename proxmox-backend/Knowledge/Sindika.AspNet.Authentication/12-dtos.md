# Data Transfer Objects (DTOs)

The library includes several DTOs for configuration and data exchange.

## Namespace

```csharp
using sindika.aspnet.authentication.DTOs;
```

---

## Argon2HashOptions

Configuration options for Argon2id password hashing.

```csharp
public class Argon2HashOptions
{
    public int MemorySizeKb { get; set; }
    public int Iterations { get; set; }
    public int Parallelism { get; set; }
    public int SaltSize { get; set; }
    public int HashSize { get; set; }
}
```

### Properties

| Property       | Type  | Description                      | Recommended  |
| -------------- | ----- | -------------------------------- | ------------ |
| `MemorySizeKb` | `int` | Memory usage in KB               | 65536-131072 |
| `Iterations`   | `int` | Number of iterations (time cost) | 3+           |
| `Parallelism`  | `int` | Degree of parallelism            | CPU count    |
| `SaltSize`     | `int` | Salt size in bytes               | 16           |
| `HashSize`     | `int` | Output hash size in bytes        | 32           |

### Configuration

```json
{
  "Security": {
    "Provider": "Argon2id",
    "Argon2id": {
      "PasswordHash": {
        "MemorySizeKb": 131072,
        "Iterations": 3,
        "Parallelism": 4,
        "SaltSize": 16,
        "HashSize": 32
      }
    }
  }
}
```

---

## Pbkdf2Options

Configuration options for PBKDF2 password hashing.

```csharp
public class Pbkdf2Options
{
    public int Iterations { get; set; }
    public int SaltSize { get; set; }
    public int HashSize { get; set; }
    public string Algorithm { get; set; } = "SHA256";
}
```

### Properties

| Property     | Type     | Description               | Recommended                  |
| ------------ | -------- | ------------------------- | ---------------------------- |
| `Iterations` | `int`    | Number of iterations      | 310000 for SHA256            |
| `SaltSize`   | `int`    | Salt size in bytes        | 16                           |
| `HashSize`   | `int`    | Output hash size in bytes | 32                           |
| `Algorithm`  | `string` | Hash algorithm            | "SHA256", "SHA384", "SHA512" |

### Configuration

```json
{
  "Security": {
    "Provider": "PBKDF2",
    "PBKDF2": {
      "PasswordHash": {
        "Iterations": 310000,
        "SaltSize": 16,
        "HashSize": 32,
        "Algorithm": "SHA256"
      }
    }
  }
}
```

---

## KeycloakSecret

Keycloak client secret configuration implementing `ISecrets`.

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

### Properties

| Property       | Type     | Description                   |
| -------------- | -------- | ----------------------------- |
| `ClientSecret` | `string` | Keycloak OAuth2 client secret |

### Methods

| Method             | Description                                                  |
| ------------------ | ------------------------------------------------------------ |
| `Validate()`       | Validates that ClientSecret is not empty                     |
| `FromDictionary()` | Populates properties from a dictionary (for secret managers) |

### Usage with Secret Manager

```csharp
// Retrieved from AWS Secrets Manager, Azure Key Vault, etc.
var secretDict = new Dictionary<string, object>
{
    { "ClientSecret", "my-secret-value" }
};

var keycloakSecret = new KeycloakSecret();
keycloakSecret.FromDictionary(secretDict);
keycloakSecret.Validate();
```

---

## KeycloakUserDto

Keycloak user information returned from the Keycloak Admin API.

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
```

### Properties

| Property                     | Type                    | Description                           |
| ---------------------------- | ----------------------- | ------------------------------------- |
| `Id`                         | `string`                | Keycloak user ID                      |
| `Username`                   | `string`                | Username                              |
| `FirstName`                  | `string`                | First name                            |
| `LastName`                   | `string`                | Last name                             |
| `Email`                      | `string`                | Email address                         |
| `EmailVerified`              | `bool`                  | Whether email is verified             |
| `CreatedTimestamp`           | `long`                  | Account creation timestamp            |
| `Enabled`                    | `bool`                  | Whether user is enabled               |
| `Totp`                       | `bool`                  | Whether TOTP is enabled               |
| `DisableableCredentialTypes` | `List<string>`          | Credential types that can be disabled |
| `RequiredActions`            | `List<string>`          | Required actions for user             |
| `NotBefore`                  | `long`                  | Token validity timestamp              |
| `Access`                     | `KeycloakUserAccessDto` | Access permissions                    |

---

## KeycloakUserAccessDto

User access permissions from Keycloak.

```csharp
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

### Properties

| Property                | Type   | Description                        |
| ----------------------- | ------ | ---------------------------------- |
| `ManageGroupMembership` | `bool` | Can manage user's group membership |
| `View`                  | `bool` | Can view user                      |
| `MapRoles`              | `bool` | Can map roles to user              |
| `Impersonate`           | `bool` | Can impersonate user               |
| `Manage`                | `bool` | Can manage user                    |

---

## Example: Parsing Keycloak User Response

```csharp
using System.Text.Json;
using sindika.aspnet.authentication.DTOs;

public class KeycloakService
{
    private readonly HttpClient _httpClient;

    public async Task<KeycloakUserDto?> GetUserAsync(string userId, string adminToken)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/admin/realms/my-realm/users/{userId}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", adminToken);

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<KeycloakUserDto>(content);
    }
}

// Usage
var user = await keycloakService.GetUserAsync("user-123", adminToken);
Console.WriteLine($"User: {user.FirstName} {user.LastName}");
Console.WriteLine($"Email: {user.Email} (Verified: {user.EmailVerified})");
Console.WriteLine($"Can manage: {user.Access.Manage}");
```

## Related Documentation

- [Password Hashers](06-password-hashers.md) - Using Argon2HashOptions and Pbkdf2Options
- [SSO - Keycloak](07-sso-keycloak.md) - Using Keycloak DTOs
- [Configuration Reference](14-configuration.md) - Complete configuration
