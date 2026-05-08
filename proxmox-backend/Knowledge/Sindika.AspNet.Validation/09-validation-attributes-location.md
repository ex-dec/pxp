# Validation Attributes — Location

**Namespace**: `Sindika.AspNet.Validation.Attributes.Location`

Location validation attributes for enforcing latitude, longitude, and coordinate precision constraints. All 3 attributes extend `System.ComponentModel.DataAnnotations.ValidationAttribute`.

> **Note**: All location attributes allow null values by default. Combine with `[Mandatory]` to enforce required fields.

---

## LatitudeRangeAttribute

Ensures a latitude value falls within a specified range. Defaults to the standard geographic range of `-90` to `90`.

| Property       | Type     | Default                                       | Description           |
| -------------- | -------- | --------------------------------------------- | --------------------- |
| `ErrorCode`    | `string` | `"VAL-LOC-001"`                               | Error code            |
| `ErrorMessage` | `string` | `"Latitude must be between {min} and {max}."` | Dynamic error message |

### Constructor

```csharp
public LatitudeRangeAttribute(double minLatitude = -90, double maxLatitude = 90)
```

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.Location;

public class LocationRequest
{
    // Default range: -90 to 90
    [LatitudeRange]
    public double Latitude { get; set; }

    // Custom range for a specific region
    [LatitudeRange(-10.5, 6.0)]
    public double? RegionalLatitude { get; set; }
}
```

### Behavior

- Allows null values.
- Parses the value as `double` using `double.TryParse()`.
- Returns "Latitude must be a valid number." if parsing fails.
- Returns range error if outside `[minLatitude, maxLatitude]`.

---

## LongitudeRangeAttribute

Ensures a longitude value falls within a specified range. Defaults to the standard geographic range of `-180` to `180`.

| Property       | Type     | Default                                        | Description           |
| -------------- | -------- | ---------------------------------------------- | --------------------- |
| `ErrorCode`    | `string` | `"VAL-LOC-002"`                                | Error code            |
| `ErrorMessage` | `string` | `"Longitude must be between {min} and {max}."` | Dynamic error message |

### Constructor

```csharp
public LongitudeRangeAttribute(double minLongitude = -180, double maxLongitude = 180)
```

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.Location;

public class LocationRequest
{
    // Default range: -180 to 180
    [LongitudeRange]
    public double Longitude { get; set; }

    // Custom range for a specific region
    [LongitudeRange(95.0, 141.0)]
    public double? IndonesiaLongitude { get; set; }
}
```

---

## LatLongDecimalPlacesAttribute

Ensures a latitude or longitude value does not exceed a specified number of decimal places.

| Property       | Type     | Default                                                 | Description           |
| -------------- | -------- | ------------------------------------------------------- | --------------------- |
| `ErrorCode`    | `string` | `"VAL-LOC-003"`                                         | Error code            |
| `ErrorMessage` | `string` | `"The value cannot have more than {n} decimal places."` | Dynamic error message |

### Constructor

```csharp
public LatLongDecimalPlacesAttribute(int maxDecimalPlaces)
```

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.Location;

public class PreciseLocationRequest
{
    [LatitudeRange]
    [LatLongDecimalPlaces(6)]
    public double Latitude { get; set; }  // -6.200000 ✓, -6.1234567 ✗

    [LongitudeRange]
    [LatLongDecimalPlaces(6)]
    public double Longitude { get; set; }
}
```

---

## Summary Table

| Attribute                   | Error Code    | Constructor Params                    | Description                        |
| --------------------------- | ------------- | ------------------------------------- | ---------------------------------- |
| `[LatitudeRange]`           | `VAL-LOC-001` | `double min = -90, double max = 90`   | Latitude range validation          |
| `[LongitudeRange]`          | `VAL-LOC-002` | `double min = -180, double max = 180` | Longitude range validation         |
| `[LatLongDecimalPlaces(n)]` | `VAL-LOC-003` | `int maxDecimalPlaces`                | Max decimal places for coordinates |

## Combined Usage Example

```csharp
using Sindika.AspNet.Validation.Attributes.General;
using Sindika.AspNet.Validation.Attributes.Location;

public class StoreLocationRequest
{
    [Mandatory]
    public string StoreName { get; set; } = string.Empty;

    [Mandatory]
    [LatitudeRange]
    [LatLongDecimalPlaces(8)]
    public double Latitude { get; set; }

    [Mandatory]
    [LongitudeRange]
    [LatLongDecimalPlaces(8)]
    public double Longitude { get; set; }
}
```
