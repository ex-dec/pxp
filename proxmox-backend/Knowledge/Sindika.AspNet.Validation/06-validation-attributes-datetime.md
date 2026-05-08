# Validation Attributes — DateTime

**Namespace**: `Sindika.AspNet.Validation.Attributes.DateTime`

DateTime validation attributes for enforcing date and time range constraints. Works in conjunction with the library's `DateTimeModelBinder` and `JsonDateTimeInputFormatter` for strict ISO 8601 DateTime parsing.

---

## DateTimeRangeAttribute

Ensures a `DateTime` field value falls within a specified date/time range. Supports both `DateTime` values and ISO 8601 string representations.

| Property       | Type              | Default                                        | Description                    |
| -------------- | ----------------- | ---------------------------------------------- | ------------------------------ |
| `MinDateTime`  | `System.DateTime` | _(constructor param)_                          | The minimum allowable DateTime |
| `MaxDateTime`  | `System.DateTime` | _(constructor param)_                          | The maximum allowable DateTime |
| `ErrorCode`    | `string`          | `"VAL-DTM-001"`                                | Error code                     |
| `ErrorMessage` | `string`          | `"The value must be between {min} and {max}."` | Dynamic error message          |

### Constructor

```csharp
public DateTimeRangeAttribute(string minDateTime, string maxDateTime)
```

| Parameter     | Type     | Description                                                       |
| ------------- | -------- | ----------------------------------------------------------------- |
| `minDateTime` | `string` | The minimum DateTime as a parseable string (e.g., `"2020-01-01"`) |
| `maxDateTime` | `string` | The maximum DateTime as a parseable string (e.g., `"2030-12-31"`) |

### Constructor Validation

- Throws `ArgumentException` if `minDateTime` or `maxDateTime` cannot be parsed.
- Throws `ArgumentException` if `minDateTime > maxDateTime`.

### Usage

```csharp
using Sindika.AspNet.Validation.Attributes.DateTime;
using Sindika.AspNet.Validation.Attributes.General;

public class CreateEventRequest
{
    [Mandatory]
    [DateTimeRange("2020-01-01", "2030-12-31")]
    public DateTime StartDate { get; set; }

    [DateTimeRange("2020-01-01T00:00:00", "2030-12-31T23:59:59")]
    public DateTime? EndDate { get; set; }
}
```

### Behavior

1. Allows null/empty values (use `[Mandatory]` for required fields).
2. If the value is a `string`, validates that it's a valid ISO 8601 DateTime format before range-checking.
3. If the value is not a `DateTime` type, returns "The value must be a valid DateTime."
4. If the DateTime falls outside `[MinDateTime, MaxDateTime]`, returns the range error.

### Error Cases

| Scenario                           | Error Message                                                                          |
| ---------------------------------- | -------------------------------------------------------------------------------------- |
| String value is not valid DateTime | `"The value must be a valid ISO 8601 DateTime format, such as '2023-01-01T00:00:00'."` |
| Value is not a DateTime type       | `"The value must be a valid DateTime."`                                                |
| Value out of range                 | `"The value must be between {min} and {max}."`                                         |

---

## Integration with DateTimeModelBinder

The `DateTimeRangeAttribute` works best when paired with the `DateTimeModelBinder` to ensure strict format enforcement:

```csharp
using Sindika.AspNet.Validation.Binders;

builder.Services.AddControllers(options =>
{
    options.ModelBinderProviders.Insert(0, new DateTimeModelBinderProvider("yyyy-MM-ddTHH:mm:ss"));
});
```

When the model binder fails to parse a DateTime, the `ValidateModelStateFilter` returns error code `VAL-DTM-000` with the message:

```
"The value provided for '{propertyName}' is not in the correct format. Use ISO 8601 format (e.g., '2023-01-01T00:00:00')."
```

## Summary Table

| Attribute                   | Error Code    | Constructor Params                       | Description           |
| --------------------------- | ------------- | ---------------------------------------- | --------------------- |
| `[DateTimeRange(min, max)]` | `VAL-DTM-001` | `string minDateTime, string maxDateTime` | DateTime within range |

### Related Error Codes

| Error Code    | Source                     | Description                                     |
| ------------- | -------------------------- | ----------------------------------------------- |
| `VAL-DTM-000` | `ValidateModelStateFilter` | Invalid DateTime format (model binding failure) |
| `VAL-DTM-001` | `DateTimeRangeAttribute`   | DateTime value out of specified range           |
