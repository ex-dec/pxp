# Error Codes Reference

Complete reference table of all error codes used by the Sindika.AspNet.Validation library.

---

## Top-Level Error Codes

These codes appear in the `code` field of the `ValidationErrorResponse` envelope.

| Error Code     | Source                      | HTTP Status | Description                                |
| -------------- | --------------------------- | ----------- | ------------------------------------------ |
| `ERR-VAL-001`  | `InputValidationMiddleware` | 400         | Input validation failed (middleware-level) |
| `ERR-INPT-007` | `ValidateModelStateFilter`  | 400         | Field/form validation errors detected      |

---

## Input Validator Error Codes

These codes appear in `inputErrors[]` array within the error details.

| Error Code     | Source Validator       | Description                             |
| -------------- | ---------------------- | --------------------------------------- |
| `ERR-INPT-001` | `JsonFormatValidator`  | Malformed JSON in request body          |
| `ERR-INPT-002` | `JsonFormatValidator`  | Unexpected error during JSON validation |
| `ERR-INPT-003` | `ContentTypeValidator` | Missing or empty Content-Type header    |
| `ERR-INPT-004` | `ContentTypeValidator` | Content-Type not in allowed list        |

---

## General Validation Attribute Error Codes (`VAL-GEN-*`)

These codes appear in `fieldErrors{}` dictionary within the error details.

| Error Code    | Attribute              | Description                                 | Default Message                                         |
| ------------- | ---------------------- | ------------------------------------------- | ------------------------------------------------------- |
| `VAL-GEN-000` | _(fallback)_           | Default code when no specific code is found | —                                                       |
| `VAL-GEN-001` | `MandatoryAttribute`   | Field is required but null/empty/whitespace | `"This field is required."`                             |
| `VAL-GEN-002` | `MinLengthAttribute`   | String is shorter than minimum              | `"The field must have at least {n} characters."`        |
| `VAL-GEN-003` | `MaxLengthAttribute`   | String exceeds maximum length               | `"The field cannot exceed {n} characters."`             |
| `VAL-GEN-004` | `ExactLengthAttribute` | String is not the exact required length     | `"The field must be exactly {n} characters long."`      |
| `VAL-GEN-005` | `UniqueAttribute`      | Value is not unique (DI service check)      | `"This value already exists. It must be unique."`       |
| `VAL-GEN-006` | `RegexAttribute`       | Value does not match regex pattern          | `"The field value does not match the required format."` |

---

## String Validation Attribute Error Codes (`VAL-STR-*`)

| Error Code    | Attribute                                         | Description                                                 |
| ------------- | ------------------------------------------------- | ----------------------------------------------------------- |
| `VAL-STR-001` | `NoWhiteSpaceAttribute`                           | Field contains whitespace                                   |
| `VAL-STR-002` | `NumberOnlyAttribute`                             | Field contains non-numeric characters                       |
| `VAL-STR-003` | `StartWithAttribute`                              | Field does not start with required prefix                   |
| `VAL-STR-004` | `EndWithAttribute`                                | Field does not end with required suffix                     |
| `VAL-STR-005` | `ContainsAttribute`                               | Field does not contain required substring                   |
| `VAL-STR-006` | `NotContainsAttribute` / `StringOptionsAttribute` | Field contains forbidden substring / not in allowed options |
| `VAL-STR-007` | `AlphaAttribute`                                  | Field contains non-alphabetic characters                    |
| `VAL-STR-008` | `NoSpecialCharAttribute`                          | Field contains special characters                           |
| `VAL-STR-009` | `AlphaSpaceQuoteAttribute`                        | Field contains characters other than alpha, space, quote    |
| `VAL-STR-010` | `AlphaNumericAttribute`                           | Field contains non-alphanumeric characters                  |
| `VAL-STR-011` | `UperCaseOnlyAttribute`                           | Field contains non-uppercase characters                     |
| `VAL-STR-012` | `LowerCaseOnlyAttribute`                          | Field contains non-lowercase characters                     |
| `VAL-STR-013` | `TitleCaseAttribute`                              | Field is not in Title Case format                           |
| `VAL-STR-014` | `SnakeCaseAttribute`                              | Field is not in snake_case format                           |
| `VAL-STR-015` | `KebabCaseAttribute`                              | Field is not in kebab-case format                           |
| `VAL-STR-016` | `CamelCaseAttribute`                              | Field is not in camelCase format                            |
| `VAL-STR-017` | `PascalCaseAttribute`                             | Field is not in PascalCase format                           |

---

## Number Validation Attribute Error Codes (`VAL-NUM-*`)

| Error Code    | Attribute                 | Description                                     |
| ------------- | ------------------------- | ----------------------------------------------- |
| `VAL-NUM-001` | `MinValueAttribute`       | Value is below minimum                          |
| `VAL-NUM-002` | `MaxValueAttribute`       | Value exceeds maximum                           |
| `VAL-NUM-003` | `RangeAttribute`          | Value is outside the specified range            |
| `VAL-NUM-004` | `DecimalPlacesAttribute`  | Value has too many decimal places               |
| `VAL-NUM-005` | `PositiveNumberAttribute` | Value is not positive                           |
| `VAL-NUM-006` | `NegativeNumberAttribute` | Value is not negative                           |
| `VAL-NUM-007` | `WholeNumberAttribute`    | Value is not a whole number                     |
| `VAL-NUM-008` | `NonZeroAttribute`        | Value is zero                                   |
| `VAL-NUM-009` | `EvenNumberAttribute`     | Value is not even                               |
| `VAL-NUM-010` | `OddNumberAttribute`      | Value is not odd                                |
| `VAL-NUM-011` | `DivisibleByAttribute`    | Value is not divisible by the specified divisor |

---

## DateTime Validation Attribute Error Codes (`VAL-DTM-*`)

| Error Code    | Source                     | Description                                                       |
| ------------- | -------------------------- | ----------------------------------------------------------------- |
| `VAL-DTM-000` | `ValidateModelStateFilter` | Invalid DateTime format (model binding failure / FormatException) |
| `VAL-DTM-001` | `DateTimeRangeAttribute`   | DateTime value is outside the specified range                     |

---

## IP Address Validation Attribute Error Codes (`VAL-IPA-*`)

| Error Code    | Attribute               | Description                   |
| ------------- | ----------------------- | ----------------------------- |
| `VAL-IPA-001` | `PrivateIPAttribute`    | Not a private IP address      |
| `VAL-IPA-002` | `PublicIPAttribute`     | Not a public IP address       |
| `VAL-IPA-003` | `OnlyIPv4Attribute`     | Not a valid IPv4 address      |
| `VAL-IPA-004` | `OnlyIPv6Attribute`     | Not a valid IPv6 address      |
| `VAL-IPA-005` | `ReservedIPAttribute`   | Not a reserved IP address     |
| `VAL-IPA-006` | `LoopbackIPAttribute`   | Not a loopback address        |
| `VAL-IPA-007` | `MulticastIPAttribute`  | Not a multicast address       |
| `VAL-IPA-008` | `UnicastIPAttribute`    | Not a unicast address         |
| `VAL-IPA-010` | `CIDRNotationAttribute` | Not in valid CIDR notation    |
| `VAL-IPA-011` | `IPRangeAttribute`      | IP not within specified range |
| `VAL-IPA-012` | `SubnetMaskAttribute`   | Not a valid subnet mask       |

---

## URL Validation Attribute Error Codes (`VAL-URL-*`)

| Error Code    | Attribute                     | Description                               |
| ------------- | ----------------------------- | ----------------------------------------- |
| `VAL-URL-001` | `ValidURLFormatAttribute`     | Not a valid URL format                    |
| `VAL-URL-002` | `DomainSpecificURLAttribute`  | URL does not belong to specified domain   |
| `VAL-URL-003` | `SecureURLAttribute`          | URL does not use HTTPS                    |
| `VAL-URL-004` | `PortCheckURLAttribute`       | URL does not use specified port           |
| `VAL-URL-005` | `IPBasedURLAttribute`         | URL is not IP-based                       |
| `VAL-URL-006` | `URLQueryParametersAttribute` | URL missing required query parameters     |
| `VAL-URL-007` | `NoFragmentURLAttribute`      | URL contains a fragment identifier        |
| `VAL-URL-008` | `URLSpecificPathAttribute`    | URL does not contain specified path       |
| `VAL-URL-009` | `AccessibleURLAttribute`      | URL is not accessible (HTTP check failed) |

---

## Location Validation Attribute Error Codes (`VAL-LOC-*`)

| Error Code    | Attribute                       | Description                            |
| ------------- | ------------------------------- | -------------------------------------- |
| `VAL-LOC-001` | `LatitudeRangeAttribute`        | Latitude value out of range            |
| `VAL-LOC-002` | `LongitudeRangeAttribute`       | Longitude value out of range           |
| `VAL-LOC-003` | `LatLongDecimalPlacesAttribute` | Coordinate has too many decimal places |

---

## Phone Validation Attribute Error Codes (`VAL-PHN-*`)

| Error Code    | Attribute                           | Description                       |
| ------------- | ----------------------------------- | --------------------------------- |
| `VAL-PHN-001` | `ValidPhoneFormatAttribute`         | Invalid phone number format       |
| `VAL-PHN-002` | `PhoneCountryCodeRequiredAttribute` | Phone number missing country code |
