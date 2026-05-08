# Validation Rules API Reference

This document provides a comprehensive reference for all validation rules available in the Nedo React Common Validation library.

## String Validation

Start with `string()`.

### Length & Content

| Method               | Description                     |
| -------------------- | ------------------------------- |
| `.min(length)`       | Minimum character length.       |
| `.max(length)`       | Maximum character length.       |
| `.nonEmpty()`        | Must not be empty.              |
| `.pattern(regex)`    | Must match the provided RegExp. |
| `.startsWith(text)`  | Must start with specific text.  |
| `.endsWith(text)`    | Must end with specific text.    |
| `.includes(text)`    | Must contain specific text.     |
| `.notContains(text)` | Must NOT contain specific text. |
| `.noWhitespace()`    | Cannot contain any whitespace.  |

### Format

| Method             | Description                                  |
| ------------------ | -------------------------------------------- |
| `.email()`         | Validates email format.                      |
| `.url()`           | Validates URL format.                        |
| `.uuid()`          | Validates UUID format.                       |
| `.numericString()` | String must contain only numeric characters. |

### Casing

| Method          | Description            |
| --------------- | ---------------------- |
| `.upperCase()`  | Must be all uppercase. |
| `.lowerCase()`  | Must be all lowercase. |
| `.titleCase()`  | Must be Title Case.    |
| `.camelCase()`  | Must be camelCase.     |
| `.pascalCase()` | Must be PascalCase.    |
| `.snakeCase()`  | Must be snake_case.    |
| `.kebabCase()`  | Must be kebab-case.    |

### Character Sets

| Method                      | Description                                                        |
| --------------------------- | ------------------------------------------------------------------ |
| `.alpha(config?)`           | Alphabetic characters (optionally allow spaces).                   |
| `.alphabeticOnly()`         | Alphabetic characters only.                                        |
| `.alphabeticWithSpaces()`   | Alphabetic characters and spaces.                                  |
| `.alphaNumeric(config?)`    | Alphanumeric characters (optionally allow spaces).                 |
| `.alphaNumericOnly()`       | Alphanumeric characters only.                                      |
| `.alphaNumericWithSpaces()` | Alphanumeric characters and spaces.                                |
| `.lettersSpacesOnly()`      | Letters and spaces only.                                           |
| `.alphaSpaceQuote()`        | Alphabetic, spaces, and single quotes (e.g., names like O'Connor). |
| `.alphaNumericNoSpecial()`  | Alphanumeric, no special characters.                               |
| `.noSpecialChars(config?)`  | Rejects special characters.                                        |

### Transformers

These methods modify the value before validation.
| Method | Description |
|--------|-------------|
| `.trim()` | Trims whitespace from both ends. |
| `.lowercase()` | Converts to lowercase. |
| `.uppercase()` | Converts to uppercase. |

### Specialized String Validators

#### Phone Numbers

| Method                  | Description                                          |
| ----------------------- | ---------------------------------------------------- |
| `.phoneNumber(config)`  | Configurable phone validation.                       |
| `.internationalPhone()` | formatted as international phone.                    |
| `.nationalPhone()`      | formatted as national phone.                         |
| `.countryCode(codes)`   | Must match one of the allowed country calling codes. |
| `.commonCountryCode()`  | Must be a common country code.                       |

#### IP Addresses

| Method                 | Description                       |
| ---------------------- | --------------------------------- |
| `.ipAddress(version?)` | Valid IP ("v4", "v6", or "both"). |
| `.ipv4()`              | IPv4 only.                        |
| `.ipv6()`              | IPv6 only.                        |
| `.privateIP()`         | Must be a private IP range.       |
| `.publicIP()`          | Must be a public IP.              |

#### Coordinates (String)

| Method                 | Description                         |
| ---------------------- | ----------------------------------- |
| `.coordinates(config)` | Validates "lat,long" string format. |

#### Money (String)

| Method                 | Description                              |
| ---------------------- | ---------------------------------------- |
| `.moneyFormat(config)` | General money format validation.         |
| `.usdFormat()`         | USD format ($1,234.56).                  |
| `.eurFormat()`         | EUR format (€1.234,56).                  |
| `.currencyCode(codes)` | ISO 4217 Currency Code (e.g., USD, EUR). |

---

## Number Validation

Start with `number()`.

### Range & Value

| Method                         | Description                        |
| ------------------------------ | ---------------------------------- |
| `.min(val, inclusive?)`        | Minimum value.                     |
| `.max(val, inclusive?)`        | Maximum value.                     |
| `.range(min, max, inclusive?)` | Value must be between min and max. |
| `.positive()`                  | > 0                                |
| `.nonNegative()`               | >= 0                               |
| `.negative()`                  | < 0                                |
| `.nonPositive()`               | <= 0                               |
| `.strictPositive()`            | > 0 (alias for positive).          |
| `.strictNegative()`            | < 0 (alias for negative).          |
| `.nonZero()`                   | Cannot be 0.                       |

### Properties

| Method                | Description                       |
| --------------------- | --------------------------------- |
| `.integer()`          | Must be an integer.               |
| `.decimalPlaces(max)` | Maximum number of decimal places. |
| `.even()`             | Must be even.                     |
| `.odd()`              | Must be odd.                      |
| `.divisibleBy(n)`     | Must be divisible by n.           |

### Specialized Number Validators

#### Money (Number)

| Method                   | Description                         |
| ------------------------ | ----------------------------------- |
| `.moneyAmount(config)`   | Configurable amount validation.     |
| `.positiveAmount()`      | Must be a positive monetary amount. |
| `.nonZeroAmount()`       | Must be non-zero monetary amount.   |
| `.amountRange(min, max)` | Money amount range.                 |

#### Location (Number)

| Method                      | Description                    |
| --------------------------- | ------------------------------ |
| `.latitude(config)`         | Valid latitude (-90 to 90).    |
| `.longitude(config)`        | Valid longitude (-180 to 180). |
| `.latitudeRange(min, max)`  | Specific latitude range.       |
| `.longitudeRange(min, max)` | Specific longitude range.      |

---

## Date Validation

Start with `date()`.

| Method               | Description            |
| -------------------- | ---------------------- |
| `.minDate(date)`     | Minimum date.          |
| `.maxDate(date)`     | Maximum date.          |
| `.between(min, max)` | Date range.            |
| `.future()`          | Must be in the future. |
| `.past()`            | Must be in the past.   |

---

## File Validation

Start with `file()`.

### General File

| Method                    | Description                                   |
| ------------------------- | --------------------------------------------- |
| `.fileType(extensions)`   | Allowed extensions (e.g., `['pdf', 'docx']`). |
| `.mimeType(types)`        | Allowed MIME types.                           |
| `.maxFileSize(bytes)`     | Maximum size in bytes.                        |
| `.minFileSize(bytes)`     | Minimum size in bytes.                        |
| `.fileSize({min, max})`   | Size range.                                   |
| `.fileNamePattern(regex)` | Filename must match pattern.                  |
| `.fileNameLength(config)` | Filename length constraints.                  |

### Image Specific

| Method                           | Description                      |
| -------------------------------- | -------------------------------- |
| `.imageType(extensions)`         | Allowed image extensions.        |
| `.maxImageSize(bytes)`           | Max image size.                  |
| `.imageDimensions(config)`       | Min/Max Width/Height.            |
| `.squareImage()`                 | Width must equal Height.         |
| `.portraitImage()`               | Height > Width.                  |
| `.landscapeImage()`              | Width > Height.                  |
| `.aspectRatio(ratio, tolerance)` | Valid aspect ratio (e.g., 16/9). |

---

## Array Validation

Start with `array()`.

| Method             | Description                              |
| ------------------ | ---------------------------------------- |
| `.items(schema)`   | Validates every item against the schema. |
| `.minItems(count)` | Minimum array length.                    |
| `.maxItems(count)` | Maximum array length.                    |
| `.nonEmpty()`      | Must have at least 1 item.               |

---

## Object Validation

Start with `object()`.

| Method               | Description                                                               |
| -------------------- | ------------------------------------------------------------------------- |
| `.shape(schemaMap)`  | Defines the schema for object properties.                                 |
| `.strict(schemaMap)` | Same as shape, but enables strict mode (implementation detail dependent). |

Example:

```typescript
object()
  .shape({
    name: string().required().compile(),
    age: number().optional().compile(),
  })
  .compile();
```

---

## Record Validation

Start with `record()`.

Used for objects with dynamic keys but consistent value types (like `Record<string, number>`).

```typescript
// Validates an object where keys are emails and values are numbers
record(string().email().compile(), number().compile()).compile();
```

---

## Union Validation

Start with `union()`.

Used when a value can match one of several schemas.

```typescript
union([string().email().compile(), string().phoneNumber().compile()]).compile();
```
