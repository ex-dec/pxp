# Validation Attributes — IP Address

**Namespace**: `Sindika.AspNet.Validation.Attributes.IpAddress`

IP Address validation attributes for enforcing network address rules, classifications, and format constraints. All 11 attributes extend `System.ComponentModel.DataAnnotations.ValidationAttribute` and use `System.Net.IPAddress.TryParse()` for IP address parsing.

> **Note**: All IP address attributes allow null/empty values by default. Combine with `[Mandatory]` to enforce required fields.

---

## PrivateIPAttribute

Ensures the IP address is a private (non-routable) IP address (e.g., `10.x.x.x`, `172.16.x.x–172.31.x.x`, `192.168.x.x`).

| Property       | Default                                          | Description   |
| -------------- | ------------------------------------------------ | ------------- |
| `ErrorCode`    | `"VAL-IPA-001"`                                  | Error code    |
| `ErrorMessage` | `"The IP address must be a private IP address."` | Error message |

```csharp
[PrivateIP]
public string InternalServerIp { get; set; }  // "192.168.1.1" ✓
```

---

## PublicIPAttribute

Ensures the IP address is a public (routable) IP address.

| Property       | Default                                         | Description   |
| -------------- | ----------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-IPA-002"`                                 | Error code    |
| `ErrorMessage` | `"The IP address must be a public IP address."` | Error message |

```csharp
[PublicIP]
public string ExternalIp { get; set; }  // "8.8.8.8" ✓
```

---

## OnlyIPv4Attribute

Ensures the IP address is a valid IPv4 address (uses `AddressFamily.InterNetwork` check).

| Property       | Default                                         | Description   |
| -------------- | ----------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-IPA-003"`                                 | Error code    |
| `ErrorMessage` | `"The IP address is not a valid IPv4 address."` | Error message |

```csharp
[OnlyIPv4]
public string ServerIp { get; set; }  // "192.168.1.1" ✓, "::1" ✗
```

---

## OnlyIPv6Attribute

Ensures the IP address is a valid IPv6 address (uses `AddressFamily.InterNetworkV6` check).

| Property       | Default                                         | Description   |
| -------------- | ----------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-IPA-004"`                                 | Error code    |
| `ErrorMessage` | `"The IP address is not a valid IPv6 address."` | Error message |

```csharp
[OnlyIPv6]
public string IPv6Address { get; set; }  // "::1" ✓, "192.168.1.1" ✗
```

---

## ReservedIPAttribute

Ensures the IP address is a reserved IP address (IANA reserved ranges).

| Property       | Default                                           | Description   |
| -------------- | ------------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-IPA-005"`                                   | Error code    |
| `ErrorMessage` | `"The IP address must be a reserved IP address."` | Error message |

```csharp
[ReservedIP]
public string ReservedAddr { get; set; }
```

---

## LoopbackIPAttribute

Ensures the IP address is a loopback address (`127.x.x.x` for IPv4 or `::1` for IPv6).

| Property       | Default                                        | Description   |
| -------------- | ---------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-IPA-006"`                                | Error code    |
| `ErrorMessage` | `"The IP address must be a loopback address."` | Error message |

```csharp
[LoopbackIP]
public string LocalAddress { get; set; }  // "127.0.0.1" ✓
```

---

## MulticastIPAttribute

Ensures the IP address is a multicast address (`224.0.0.0–239.255.255.255`).

| Property       | Default                                         | Description   |
| -------------- | ----------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-IPA-007"`                                 | Error code    |
| `ErrorMessage` | `"The IP address must be a multicast address."` | Error message |

```csharp
[MulticastIP]
public string MulticastAddr { get; set; }
```

---

## UnicastIPAttribute

Ensures the IP address is a unicast address.

| Property       | Default                                       | Description   |
| -------------- | --------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-IPA-008"`                               | Error code    |
| `ErrorMessage` | `"The IP address must be a unicast address."` | Error message |

```csharp
[UnicastIP]
public string UnicastAddr { get; set; }
```

---

## CIDRNotationAttribute

Ensures the value is in valid CIDR notation (e.g., `192.168.1.0/24`).

| Property       | Default                                       | Description   |
| -------------- | --------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-IPA-010"`                               | Error code    |
| `ErrorMessage` | `"The value must be in valid CIDR notation."` | Error message |

```csharp
[CIDRNotation]
public string Subnet { get; set; }  // "192.168.1.0/24" ✓
```

---

## IPRangeAttribute

Ensures the IP address falls within a specified IP range.

| Property       | Default                                                | Description           |
| -------------- | ------------------------------------------------------ | --------------------- |
| `ErrorCode`    | `"VAL-IPA-011"`                                        | Error code            |
| `ErrorMessage` | `"The IP address must be within the specified range."` | Dynamic error message |

**Constructor**: `IPRangeAttribute(string startIp, string endIp)`

```csharp
[IPRange("192.168.1.1", "192.168.1.254")]
public string AllowedIp { get; set; }
```

---

## SubnetMaskAttribute

Ensures the value is a valid subnet mask.

| Property       | Default                                    | Description   |
| -------------- | ------------------------------------------ | ------------- |
| `ErrorCode`    | `"VAL-IPA-012"`                            | Error code    |
| `ErrorMessage` | `"The value must be a valid subnet mask."` | Error message |

```csharp
[SubnetMask]
public string Mask { get; set; }  // "255.255.255.0" ✓
```

---

## Summary Table

| Attribute               | Error Code    | Constructor Params             | Description          |
| ----------------------- | ------------- | ------------------------------ | -------------------- |
| `[PrivateIP]`           | `VAL-IPA-001` | _(none)_                       | Private IP address   |
| `[PublicIP]`            | `VAL-IPA-002` | _(none)_                       | Public IP address    |
| `[OnlyIPv4]`            | `VAL-IPA-003` | _(none)_                       | IPv4 only            |
| `[OnlyIPv6]`            | `VAL-IPA-004` | _(none)_                       | IPv6 only            |
| `[ReservedIP]`          | `VAL-IPA-005` | _(none)_                       | Reserved IP address  |
| `[LoopbackIP]`          | `VAL-IPA-006` | _(none)_                       | Loopback address     |
| `[MulticastIP]`         | `VAL-IPA-007` | _(none)_                       | Multicast address    |
| `[UnicastIP]`           | `VAL-IPA-008` | _(none)_                       | Unicast address      |
| `[CIDRNotation]`        | `VAL-IPA-010` | _(none)_                       | CIDR notation format |
| `[IPRange(start, end)]` | `VAL-IPA-011` | `string startIp, string endIp` | IP within range      |
| `[SubnetMask]`          | `VAL-IPA-012` | _(none)_                       | Valid subnet mask    |

## Combined Usage Example

```csharp
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.IpAddress;

public class NetworkConfigRequest
{
    [Mandatory]
    [OnlyIPv4]
    [PrivateIP]
    public string ServerIp { get; set; } = string.Empty;

    [OnlyIPv4]
    [SubnetMask]
    public string? SubnetMask { get; set; }

    [CIDRNotation]
    public string? NetworkCidr { get; set; }

    [OnlyIPv4]
    [IPRange("10.0.0.1", "10.0.0.254")]
    public string? AllowedClientIp { get; set; }
}
```
