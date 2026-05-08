# Validation Attributes — String

**Namespace**: `Sindika.AspNet.Validation.Attributes.String`

String validation attributes for enforcing character patterns, casing conventions, and content constraints. All 18 attributes extend `System.ComponentModel.DataAnnotations.ValidationAttribute`.

> **Note**: All string attributes allow null/empty values by default. Combine with `[Mandatory]` from `Sindika.AspNet.Validation.Attributes.General` to enforce required fields.

---

## NoWhiteSpaceAttribute

Ensures the field does not contain whitespace characters.

| Property       | Default                                    | Description   |
| -------------- | ------------------------------------------ | ------------- |
| `ErrorCode`    | `"VAL-STR-001"`                            | Error code    |
| `ErrorMessage` | `"The field must not contain whitespace."` | Error message |

```csharp
[NoWhiteSpace]
public string Username { get; set; }
```

---

## NumberOnlyAttribute

Ensures the field contains only numeric digit characters (`0-9`).

| Property       | Default                                             | Description   |
| -------------- | --------------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-002"`                                     | Error code    |
| `ErrorMessage` | `"The field must contain only numeric characters."` | Error message |

```csharp
[NumberOnly]
public string ZipCode { get; set; }
```

**Regex**: `^[0-9]+$`

---

## StartWithAttribute

Ensures the field value starts with a specified prefix string.

| Property       | Default                                   | Description           |
| -------------- | ----------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-STR-003"`                           | Error code            |
| `ErrorMessage` | `"The field must start with '{prefix}'."` | Dynamic error message |

**Constructor**: `StartWithAttribute(string prefix)`

```csharp
[StartWith("INV-")]
public string InvoiceNumber { get; set; }
```

---

## EndWithAttribute

Ensures the field value ends with a specified suffix string.

| Property       | Default                                 | Description           |
| -------------- | --------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-STR-004"`                         | Error code            |
| `ErrorMessage` | `"The field must end with '{suffix}'."` | Dynamic error message |

**Constructor**: `EndWithAttribute(string suffix)`

```csharp
[EndWith(".pdf")]
public string FileName { get; set; }
```

---

## ContainsAttribute

Ensures the field value contains a specified substring.

| Property       | Default                                   | Description           |
| -------------- | ----------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-STR-005"`                           | Error code            |
| `ErrorMessage` | `"The field must contain '{substring}'."` | Dynamic error message |

**Constructor**: `ContainsAttribute(string substring)`

```csharp
[Contains("@")]
public string Email { get; set; }
```

---

## NotContainsAttribute

Ensures the field value does **not** contain a specified substring.

| Property       | Default                                       | Description           |
| -------------- | --------------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-STR-006"`                               | Error code            |
| `ErrorMessage` | `"The field must not contain '{substring}'."` | Dynamic error message |

**Constructor**: `NotContainsAttribute(string substring)`

```csharp
[NotContains("<script>")]
public string Comment { get; set; }
```

---

## StringOptionsAttribute

Ensures the field value matches one of the specified allowed options (enum-like validation for strings).

| Property       | Default                                                             | Description           |
| -------------- | ------------------------------------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-STR-006"`                                                     | Error code            |
| `ErrorMessage` | `"The field must contain one of the following options: {options}."` | Dynamic error message |

**Constructor**: `StringOptionsAttribute(params string[] allowedOptions)`

```csharp
[StringOptions("active", "inactive", "pending")]
public string Status { get; set; }

[StringOptions("admin", "user", "moderator")]
public string Role { get; set; }
```

---

## AlphaAttribute

Ensures the field contains only alphabetic characters (`a-z`, `A-Z`).

| Property       | Default                                                | Description   |
| -------------- | ------------------------------------------------------ | ------------- |
| `ErrorCode`    | `"VAL-STR-007"`                                        | Error code    |
| `ErrorMessage` | `"The field must contain only alphabetic characters."` | Error message |

**Regex**: `^[a-zA-Z]+$`

```csharp
[Alpha]
public string FirstName { get; set; }
```

---

## NoSpecialCharAttribute

Ensures the field does not contain special characters.

| Property       | Default                                            | Description   |
| -------------- | -------------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-008"`                                    | Error code    |
| `ErrorMessage` | `"The field must not contain special characters."` | Error message |

```csharp
[NoSpecialChar]
public string DisplayName { get; set; }
```

---

## AlphaSpaceQuoteAttribute

Ensures the field contains only alphabetic characters, spaces, and quote characters.

| Property       | Default                                                                    | Description   |
| -------------- | -------------------------------------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-009"`                                                            | Error code    |
| `ErrorMessage` | `"The field must contain only alphabetic characters, spaces, and quotes."` | Error message |

```csharp
[AlphaSpaceQuote]
public string FullName { get; set; }  // "John O'Brien" ✓
```

---

## AlphaNumericAttribute

Ensures the field contains only alphanumeric characters (`a-z`, `A-Z`, `0-9`).

| Property       | Default                                                  | Description   |
| -------------- | -------------------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-010"`                                          | Error code    |
| `ErrorMessage` | `"The field must contain only alphanumeric characters."` | Error message |

**Regex**: `^[a-zA-Z0-9]+$`

```csharp
[AlphaNumeric]
public string ProductCode { get; set; }
```

---

## UpperCaseOnlyAttribute

Ensures the field contains only uppercase characters.

| Property       | Default                                               | Description   |
| -------------- | ----------------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-011"`                                       | Error code    |
| `ErrorMessage` | `"The field must contain only uppercase characters."` | Error message |

> **Note**: The class name in source is `UperCaseOnlyAttribute` (typo preserved for compatibility).

```csharp
using Sindika.AspNet.Validation.Attributes.String;

[UperCaseOnly]
public string CountryCode { get; set; }  // "US" ✓, "us" ✗
```

---

## LowerCaseOnlyAttribute

Ensures the field contains only lowercase characters.

| Property       | Default                                               | Description   |
| -------------- | ----------------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-012"`                                       | Error code    |
| `ErrorMessage` | `"The field must contain only lowercase characters."` | Error message |

```csharp
[LowerCaseOnly]
public string Slug { get; set; }  // "my-slug" — note: depends on regex, may require alpha only
```

---

## TitleCaseAttribute

Ensures the field value is in Title Case format (each word starts with an uppercase letter).

| Property       | Default                                     | Description   |
| -------------- | ------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-013"`                             | Error code    |
| `ErrorMessage` | `"The field must be in Title Case format."` | Error message |

```csharp
[TitleCase]
public string BookTitle { get; set; }  // "The Great Gatsby" ✓
```

---

## SnakeCaseAttribute

Ensures the field value is in snake_case format.

| Property       | Default                                     | Description   |
| -------------- | ------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-014"`                             | Error code    |
| `ErrorMessage` | `"The field must be in snake_case format."` | Error message |

```csharp
[SnakeCase]
public string ColumnName { get; set; }  // "user_name" ✓
```

---

## KebabCaseAttribute

Ensures the field value is in kebab-case format.

| Property       | Default                                     | Description   |
| -------------- | ------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-015"`                             | Error code    |
| `ErrorMessage` | `"The field must be in kebab-case format."` | Error message |

```csharp
[KebabCase]
public string UrlSlug { get; set; }  // "my-blog-post" ✓
```

---

## CamelCaseAttribute

Ensures the field value is in camelCase format.

| Property       | Default                                    | Description   |
| -------------- | ------------------------------------------ | ------------- |
| `ErrorCode`    | `"VAL-STR-016"`                            | Error code    |
| `ErrorMessage` | `"The field must be in camelCase format."` | Error message |

**Regex**: `^[a-z]+([A-Z][a-z]*)*$`

```csharp
[CamelCase]
public string VariableName { get; set; }  // "firstName" ✓
```

---

## PascalCaseAttribute

Ensures the field value is in PascalCase format.

| Property       | Default                                     | Description   |
| -------------- | ------------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-STR-017"`                             | Error code    |
| `ErrorMessage` | `"The field must be in PascalCase format."` | Error message |

```csharp
[PascalCase]
public string ClassName { get; set; }  // "UserProfile" ✓
```

---

## Summary Table

| Attribute              | Error Code    | Constructor Params        | Description                           |
| ---------------------- | ------------- | ------------------------- | ------------------------------------- |
| `[NoWhiteSpace]`       | `VAL-STR-001` | _(none)_                  | No whitespace characters              |
| `[NumberOnly]`         | `VAL-STR-002` | _(none)_                  | Only digit characters (0-9)           |
| `[StartWith(prefix)]`  | `VAL-STR-003` | `string prefix`           | Must start with prefix                |
| `[EndWith(suffix)]`    | `VAL-STR-004` | `string suffix`           | Must end with suffix                  |
| `[Contains(sub)]`      | `VAL-STR-005` | `string substring`        | Must contain substring                |
| `[NotContains(sub)]`   | `VAL-STR-006` | `string substring`        | Must not contain substring            |
| `[StringOptions(...)]` | `VAL-STR-006` | `params string[] options` | Must match one of the allowed options |
| `[Alpha]`              | `VAL-STR-007` | _(none)_                  | Only alphabetic characters            |
| `[NoSpecialChar]`      | `VAL-STR-008` | _(none)_                  | No special characters                 |
| `[AlphaSpaceQuote]`    | `VAL-STR-009` | _(none)_                  | Alphabetic, spaces, and quotes only   |
| `[AlphaNumeric]`       | `VAL-STR-010` | _(none)_                  | Only alphanumeric characters          |
| `[UperCaseOnly]`       | `VAL-STR-011` | _(none)_                  | Uppercase only                        |
| `[LowerCaseOnly]`      | `VAL-STR-012` | _(none)_                  | Lowercase only                        |
| `[TitleCase]`          | `VAL-STR-013` | _(none)_                  | Title Case format                     |
| `[SnakeCase]`          | `VAL-STR-014` | _(none)_                  | snake_case format                     |
| `[KebabCase]`          | `VAL-STR-015` | _(none)_                  | kebab-case format                     |
| `[CamelCase]`          | `VAL-STR-016` | _(none)_                  | camelCase format                      |
| `[PascalCase]`         | `VAL-STR-017` | _(none)_                  | PascalCase format                     |

## Combined Usage Example

```csharp
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.String;

public class CreateProjectRequest
{
    [Mandatory]
    [MinLength(3)]
    [MaxLength(50)]
    [AlphaNumeric]
    public string ProjectCode { get; set; } = string.Empty;

    [Mandatory]
    [MinLength(5)]
    [MaxLength(200)]
    public string ProjectName { get; set; } = string.Empty;

    [Mandatory]
    [StringOptions("active", "inactive", "archived")]
    public string Status { get; set; } = string.Empty;

    [KebabCase]
    [MaxLength(100)]
    public string? Slug { get; set; }

    [NoWhiteSpace]
    [AlphaNumeric]
    public string? InternalCode { get; set; }
}
```
