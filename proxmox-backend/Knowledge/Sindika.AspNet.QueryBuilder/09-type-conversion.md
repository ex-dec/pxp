# Type Conversion

## Overview

The `ExpressionBuilder` includes robust type conversion capabilities that automatically convert filter values to the appropriate property types. This is essential because filter values typically come from HTTP query strings as strings and must be converted to match entity property types.

## Supported Types

The library supports automatic conversion to the following types:

| Type             | Example Values                           | Notes                       |
| ---------------- | ---------------------------------------- | --------------------------- |
| `string`         | `"Hello"`, `"World"`                     | Direct pass-through         |
| `Guid`           | `"550e8400-e29b-41d4-a716-446655440000"` | Standard GUID format        |
| `int`            | `"123"`, `"-456"`                        | 32-bit signed integer       |
| `long`           | `"9223372036854775807"`                  | 64-bit signed integer       |
| `bool`           | `"true"`, `"false"`, `"True"`, `"False"` | Case-insensitive            |
| `double`         | `"123.45"`, `"-0.5"`                     | Floating-point number       |
| `DateTime`       | `"2024-01-15"`, `"2024-01-15T10:30:00"`  | ISO 8601 format recommended |
| `DateTimeOffset` | `"2024-01-15T10:30:00+07:00"`            | With timezone offset        |

### Nullable Types

All above types are also supported as nullable variants:

- `int?`, `long?`, `bool?`, `double?`
- `Guid?`
- `DateTime?`, `DateTimeOffset?`

For nullable types, an empty or null value returns `null`.

## Conversion Methods

### ParseString (Internal)

Converts a string value to the target type:

```csharp
private static object? ParseString(string value, Type targetType)
```

#### Behavior

1. Gets the underlying type for nullable types
2. Returns `null` for empty strings when target is nullable
3. Attempts to parse the string using `TryParse` methods
4. Throws `ArgumentException` for invalid formats

### ParseJsonElement (Internal)

Converts a `System.Text.Json.JsonElement` to the target type:

```csharp
private static object ParseJsonElement(JsonElement element, Type targetType)
```

#### Behavior

1. Used by `BuildDynamicPredicate<T>()` when working with JSON payloads
2. Handles JSON value types directly
3. Supports the same types as string parsing

## Conversion Examples

### String to Primitive Types

```csharp
// Filter value conversion examples:
{ Field: "Price", Operator: "gt", Value: "99.99" }      // → 99.99 (double)
{ Field: "Quantity", Operator: "eq", Value: "100" }     // → 100 (int)
{ Field: "IsActive", Operator: "eq", Value: "true" }    // → true (bool)
{ Field: "Id", Operator: "eq", Value: "550e8400-e29b-41d4-a716-446655440000" } // → Guid
```

### Date/Time Conversion

```csharp
// DateTime examples
{ Field: "CreatedAt", Operator: "gt", Value: "2024-01-01" }
{ Field: "CreatedAt", Operator: "bt", Value: "2024-01-01, 2024-12-31" }

// DateTimeOffset examples
{ Field: "UpdatedAt", Operator: "gt", Value: "2024-01-01T00:00:00+07:00" }
```

### Nullable Type Handling

```csharp
// When property is nullable (e.g., DateTimeOffset?)
{ Field: "DeletedAt", Operator: "nu", Value: "" }  // Checks if null
{ Field: "DeletedAt", Operator: "nn", Value: "" }  // Checks if not null

// Empty value for nullable types
{ Field: "OptionalId", Operator: "eq", Value: "" }  // Evaluates as null
```

## Between and In Operators

For operators that accept multiple values (`bt`, `nb`, `in`, `nin`), each value is converted individually:

### Between Operator

```csharp
{ Field: "Price", Operator: "bt", Value: "10.5, 100.99" }
// Converted to: 10.5 (double) and 100.99 (double)

{ Field: "CreatedAt", Operator: "bt", Value: "2024-01-01, 2024-12-31" }
// Converted to: DateTime(2024-01-01) and DateTime(2024-12-31)
```

### In Operator

```csharp
{ Field: "Status", Operator: "in", Value: "Active, Pending, Review" }
// Converted to: string[] { "Active", "Pending", "Review" }

{ Field: "CategoryId", Operator: "in", Value: "1, 2, 3, 4" }
// Converted to: int[] { 1, 2, 3, 4 }

{ Field: "Id", Operator: "in", Value: "guid1, guid2, guid3" }
// Converted to: Guid[] { Guid1, Guid2, Guid3 }
```

## JsonElement Handling

When using `BuildDynamicPredicate<T>()` with JSON data, the library handles `System.Text.Json.JsonElement`:

```csharp
// From JSON payload:
{
    "Id": "550e8400-e29b-41d4-a716-446655440000",
    "Price": 99.99,
    "IsActive": true
}

// Dictionary from deserialization:
var identifiers = new Dictionary<string, object>
{
    { "Id", jsonElement1 },     // JsonElement with Guid string
    { "Price", jsonElement2 },  // JsonElement with number
    { "IsActive", jsonElement3 } // JsonElement with boolean
};

var predicate = expressionBuilder.BuildDynamicPredicate<Product>(identifiers);
// Each JsonElement is converted to its appropriate type
```

## Error Handling

The library provides clear error messages for conversion failures:

| Error                                                      | Example                                         |
| ---------------------------------------------------------- | ----------------------------------------------- |
| `ArgumentException: Invalid GUID format for value 'X'`     | `{ Value: "not-a-guid" }` for Guid property     |
| `ArgumentException: Invalid integer format for value 'X'`  | `{ Value: "abc" }` for int property             |
| `ArgumentException: Invalid boolean format for value 'X'`  | `{ Value: "maybe" }` for bool property          |
| `ArgumentException: Invalid DateTime format for value 'X'` | `{ Value: "not-a-date" }` for DateTime property |
| `InvalidOperationException: Cannot parse string to X`      | Unsupported target type                         |

## Automatic Type Detection

The library detects the target type from the entity property:

```csharp
public class Product
{
    public Guid Id { get; set; }          // Filters auto-convert to Guid
    public string Name { get; set; }      // Filters stay as string
    public decimal Price { get; set; }    // Filters auto-convert to decimal
    public int Stock { get; set; }        // Filters auto-convert to int
    public bool IsActive { get; set; }    // Filters auto-convert to bool
    public DateTimeOffset? CreatedAt { get; set; }  // Filters auto-convert to DateTimeOffset
}
```

## Best Practices

### Use Consistent Date Formats

```csharp
// Recommended: ISO 8601 format
{ Field: "CreatedAt", Operator: "eq", Value: "2024-01-15T10:30:00Z" }
{ Field: "CreatedAt", Operator: "eq", Value: "2024-01-15T10:30:00+07:00" }

// Also works but less precise:
{ Field: "CreatedAt", Operator: "eq", Value: "2024-01-15" }
```

### Handle Conversion Errors

```csharp
try
{
    var result = await expressionBuilder.BuildPaginationQuery(query, dbQuery);
    return Ok(result);
}
catch (ArgumentException ex)
{
    // Handle invalid filter value format
    return BadRequest(new { Error = ex.Message });
}
```

### Validate Input Before Filtering

```csharp
// Validate GUID before sending to filter
if (Guid.TryParse(filterValue, out _))
{
    filters.Add(new Filter { Field = "Id", Operator = "eq", Value = filterValue });
}
```

## Related Documentation

- [Filter Operators Reference](./04-filter-operators.md)
- [ExpressionBuilder Class](./03-expression-builder.md)
- [Usage Examples](./10-examples.md)
