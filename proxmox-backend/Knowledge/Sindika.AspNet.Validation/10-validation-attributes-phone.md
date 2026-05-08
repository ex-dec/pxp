# Validation Attributes — Phone

**Namespace**: `Sindika.AspNet.Validation.Attributes.Phone`

Phone number validation attributes for enforcing phone number format and country code requirements. All 2 attributes extend `System.ComponentModel.DataAnnotations.ValidationAttribute`.

> **Note**: All phone attributes allow null/empty values by default. Combine with `[Mandatory]` to enforce required fields.

---

## ValidPhoneFormatAttribute

Ensures the phone number is in a valid format. Supports both international format (with `+` country code) and local format.

| Property       | Type     | Default                                 | Description   |
| -------------- | -------- | --------------------------------------- | ------------- |
| `ErrorCode`    | `string` | `"VAL-PHN-001"`                         | Error code    |
| `ErrorMessage` | `string` | `"The phone number format is invalid."` | Error message |

### Supported Formats

| Format                          | Example             | Valid? |
| ------------------------------- | ------------------- | ------ |
| International with country code | `+6281234567890`    | ✓      |
| International with spaces       | `+62 812 34567890`  | ✓      |
| International with dashes       | `+62-812-3456-7890` | ✓      |
| Local (10-15 digits)            | `08821334678`       | ✓      |
| Local with dashes               | `0882-1334-678`     | ✓      |
| Local with spaces               | `0882 1334 678`     | ✓      |
| Too short                       | `12345`             | ✗      |
| Invalid characters              | `+62abc12345`       | ✗      |

### Regex Pattern

```
^(\+\d{1,4}[-\s]?\d{1,4}[-\s]?\d{4,10}|\d{10,15})$
```

> Dashes and spaces are stripped before regex matching.

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.Phone;
using Sindika.AspNet.Validation.Attributes.General;

public class ContactInfoRequest
{
    [Mandatory]
    [ValidPhoneFormat]
    public string PhoneNumber { get; set; } = string.Empty;

    [ValidPhoneFormat(ErrorMessage = "Please enter a valid fax number.")]
    public string? FaxNumber { get; set; }
}
```

---

## PhoneCountryCodeRequiredAttribute

Ensures the phone number starts with a country code prefix (e.g., `+62`, `+1`, `+44`).

| Property       | Type     | Default                                           | Description   |
| -------------- | -------- | ------------------------------------------------- | ------------- |
| `ErrorCode`    | `string` | `"VAL-PHN-002"`                                   | Error code    |
| `ErrorMessage` | `string` | `"The phone number must include a country code."` | Error message |

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.Phone;

public class InternationalContactRequest
{
    [Mandatory]
    [PhoneCountryCodeRequired]
    [ValidPhoneFormat]
    public string PhoneNumber { get; set; } = string.Empty;
    // "+6281234567890" ✓
    // "081234567890" ✗ (missing country code)
}
```

---

## Summary Table

| Attribute                    | Error Code    | Constructor Params | Description                       |
| ---------------------------- | ------------- | ------------------ | --------------------------------- |
| `[ValidPhoneFormat]`         | `VAL-PHN-001` | _(none)_           | Valid phone number format         |
| `[PhoneCountryCodeRequired]` | `VAL-PHN-002` | _(none)_           | Must include country code (`+XX`) |

## Combined Usage Example

```csharp
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.Phone;

public class RegisterUserRequest
{
    [Mandatory]
    [PhoneCountryCodeRequired]
    [ValidPhoneFormat]
    public string PrimaryPhone { get; set; } = string.Empty;

    [ValidPhoneFormat]
    public string? SecondaryPhone { get; set; }
}
```
