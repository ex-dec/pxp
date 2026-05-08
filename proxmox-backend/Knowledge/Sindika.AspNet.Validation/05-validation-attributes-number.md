# Validation Attributes — Number

**Namespace**: `Sindika.AspNet.Validation.Attributes.Number`

Numeric validation attributes for enforcing value constraints, precision, and parity. All 11 attributes extend `System.ComponentModel.DataAnnotations.ValidationAttribute`.

> **Note**: All number attributes allow null/empty values by default. Combine with `[Mandatory]` to enforce required fields. Values are parsed as `double` or `decimal` depending on the attribute.

---

## MinValueAttribute

Ensures a numeric field is not less than a specified minimum value.

| Property       | Default                                    | Description           |
| -------------- | ------------------------------------------ | --------------------- |
| `ErrorCode`    | `"VAL-NUM-001"`                            | Error code            |
| `ErrorMessage` | `"The value must be at least {MinValue}."` | Dynamic error message |

**Constructor**: `MinValueAttribute(double minValue)`

```csharp
[MinValue(0)]
public decimal Price { get; set; }

[MinValue(1, ErrorMessage = "Quantity must be at least 1.")]
public int Quantity { get; set; }
```

---

## MaxValueAttribute

Ensures a numeric field does not exceed a specified maximum value.

| Property       | Default                                   | Description           |
| -------------- | ----------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-NUM-002"`                           | Error code            |
| `ErrorMessage` | `"The value must not exceed {MaxValue}."` | Dynamic error message |

**Constructor**: `MaxValueAttribute(double maxValue)`

```csharp
[MaxValue(100)]
public int Percentage { get; set; }

[MaxValue(999999.99)]
public decimal MaxPrice { get; set; }
```

---

## RangeAttribute

Ensures a numeric field value falls within a specified minimum and maximum range.

| Property       | Default                                                  | Description           |
| -------------- | -------------------------------------------------------- | --------------------- |
| `MinValue`     | _(constructor param)_                                    | Minimum value         |
| `MaxValue`     | _(constructor param)_                                    | Maximum value         |
| `ErrorCode`    | `"VAL-NUM-003"`                                          | Error code            |
| `ErrorMessage` | `"The value must be between {MinValue} and {MaxValue}."` | Dynamic error message |

**Constructor**: `RangeAttribute(double minValue, double maxValue)`

> **Note**: This is the library's custom `RangeAttribute` from `Sindika.AspNet.Validation.Attributes.Number`, not the built-in `System.ComponentModel.DataAnnotations.RangeAttribute`. Be sure to use the correct `using` directive.

```csharp
using Sindika.AspNet.Validation.Attributes.Number;

[Range(18, 120)]
public int Age { get; set; }

[Range(0.01, 99999.99)]
public decimal Price { get; set; }
```

---

## DecimalPlacesAttribute

Ensures a numeric field does not exceed a specified number of decimal places.

| Property           | Default                                                                | Description                    |
| ------------------ | ---------------------------------------------------------------------- | ------------------------------ |
| `MaxDecimalPlaces` | _(constructor param)_                                                  | Maximum allowed decimal places |
| `ErrorCode`        | `"VAL-NUM-004"`                                                        | Error code                     |
| `ErrorMessage`     | `"The value cannot have more than {MaxDecimalPlaces} decimal places."` | Dynamic error message          |

**Constructor**: `DecimalPlacesAttribute(int maxDecimalPlaces)`

```csharp
[DecimalPlaces(2)]
public decimal Price { get; set; }  // 99.99 ✓, 99.999 ✗

[DecimalPlaces(4)]
public decimal ExchangeRate { get; set; }
```

### Behavior

- Parses the value as `decimal`.
- Uses `decimal.GetBits()` to determine the number of decimal places.
- Returns error if the value is not numeric.

---

## PositiveNumberAttribute

Ensures a numeric field contains a positive value (greater than zero).

| Property       | Default                                  | Description   |
| -------------- | ---------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-NUM-005"`                          | Error code    |
| `ErrorMessage` | `"The value must be a positive number."` | Error message |

```csharp
[PositiveNumber]
public decimal Amount { get; set; }
```

---

## NegativeNumberAttribute

Ensures a numeric field contains a negative value (less than zero).

| Property       | Default                                  | Description   |
| -------------- | ---------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-NUM-006"`                          | Error code    |
| `ErrorMessage` | `"The value must be a negative number."` | Error message |

```csharp
[NegativeNumber]
public decimal Adjustment { get; set; }
```

---

## WholeNumberAttribute

Ensures a numeric field contains a whole number (integer — no decimal part).

| Property       | Default                               | Description   |
| -------------- | ------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-NUM-007"`                       | Error code    |
| `ErrorMessage` | `"The value must be a whole number."` | Error message |

```csharp
[WholeNumber]
public decimal ItemCount { get; set; }
```

---

## NonZeroAttribute

Ensures a numeric field is not zero.

| Property       | Default                         | Description   |
| -------------- | ------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-NUM-008"`                 | Error code    |
| `ErrorMessage` | `"The value must not be zero."` | Error message |

```csharp
[NonZero]
public int Divisor { get; set; }
```

---

## EvenNumberAttribute

Ensures a numeric field contains an even number.

| Property       | Default                               | Description   |
| -------------- | ------------------------------------- | ------------- |
| `ErrorCode`    | `"VAL-NUM-009"`                       | Error code    |
| `ErrorMessage` | `"The value must be an even number."` | Error message |

```csharp
[EvenNumber]
public int TeamSize { get; set; }
```

---

## OddNumberAttribute

Ensures a numeric field contains an odd number.

| Property       | Default                              | Description   |
| -------------- | ------------------------------------ | ------------- |
| `ErrorCode`    | `"VAL-NUM-010"`                      | Error code    |
| `ErrorMessage` | `"The value must be an odd number."` | Error message |

```csharp
[OddNumber]
public int LaneNumber { get; set; }
```

---

## DivisibleByAttribute

Ensures a numeric field value is divisible by a specified divisor.

| Property       | Default                                       | Description           |
| -------------- | --------------------------------------------- | --------------------- |
| `ErrorCode`    | `"VAL-NUM-011"`                               | Error code            |
| `ErrorMessage` | `"The value must be divisible by {divisor}."` | Dynamic error message |

**Constructor**: `DivisibleByAttribute(double divisor)`

```csharp
[DivisibleBy(5)]
public int PageSize { get; set; }  // 10 ✓, 7 ✗

[DivisibleBy(0.25)]
public decimal QuarterHour { get; set; }
```

---

## Summary Table

| Attribute            | Error Code    | Constructor Params                 | Description          |
| -------------------- | ------------- | ---------------------------------- | -------------------- |
| `[MinValue(n)]`      | `VAL-NUM-001` | `double minValue`                  | Value ≥ minimum      |
| `[MaxValue(n)]`      | `VAL-NUM-002` | `double maxValue`                  | Value ≤ maximum      |
| `[Range(min, max)]`  | `VAL-NUM-003` | `double minValue, double maxValue` | Value within range   |
| `[DecimalPlaces(n)]` | `VAL-NUM-004` | `int maxDecimalPlaces`             | Max decimal places   |
| `[PositiveNumber]`   | `VAL-NUM-005` | _(none)_                           | Value > 0            |
| `[NegativeNumber]`   | `VAL-NUM-006` | _(none)_                           | Value < 0            |
| `[WholeNumber]`      | `VAL-NUM-007` | _(none)_                           | No decimal part      |
| `[NonZero]`          | `VAL-NUM-008` | _(none)_                           | Value ≠ 0            |
| `[EvenNumber]`       | `VAL-NUM-009` | _(none)_                           | Even number          |
| `[OddNumber]`        | `VAL-NUM-010` | _(none)_                           | Odd number           |
| `[DivisibleBy(n)]`   | `VAL-NUM-011` | `double divisor`                   | Divisible by divisor |

## Combined Usage Example

```csharp
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.Number;

public class CreateOrderRequest
{
    [Mandatory]
    [PositiveNumber]
    [WholeNumber]
    public int Quantity { get; set; }

    [Mandatory]
    [PositiveNumber]
    [DecimalPlaces(2)]
    [Range(0.01, 999999.99)]
    public decimal UnitPrice { get; set; }

    [PositiveNumber]
    [MaxValue(100)]
    [DecimalPlaces(2)]
    public decimal? DiscountPercent { get; set; }
}
```
