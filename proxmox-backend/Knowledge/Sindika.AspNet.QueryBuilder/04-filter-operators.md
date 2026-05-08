# Filter Operators Reference

## Overview

The `ExpressionBuilder` supports a comprehensive set of filter operators that can be applied to entity properties. Operators are specified in the `Filter.Operator` property as string codes.

## Filter Structure

Each filter in `PaginationQuery.Filters` has the following structure:

```csharp
public class Filter
{
    public string Field { get; set; }     // Property path (e.g., "Name" or "Category.Name")
    public string Operator { get; set; }  // Operator code (e.g., "eq", "cn", "gt")
    public string Value { get; set; }     // Filter value as string
}
```

## Operator Categories

### Comparison Operators

| Operator | Name                  | Description              | Example                                                 |
| -------- | --------------------- | ------------------------ | ------------------------------------------------------- |
| `eq`     | Equal                 | Exact match              | `{ Field: "Status", Operator: "eq", Value: "Active" }`  |
| `ne`     | Not Equal             | Not matching             | `{ Field: "Status", Operator: "ne", Value: "Deleted" }` |
| `lt`     | Less Than             | Strictly less than       | `{ Field: "Price", Operator: "lt", Value: "100" }`      |
| `le`     | Less Than or Equal    | Less than or equal to    | `{ Field: "Price", Operator: "le", Value: "100" }`      |
| `gt`     | Greater Than          | Strictly greater than    | `{ Field: "Price", Operator: "gt", Value: "50" }`       |
| `ge`     | Greater Than or Equal | Greater than or equal to | `{ Field: "Price", Operator: "ge", Value: "50" }`       |

### Range Operators

| Operator | Name        | Description                             | Example                                                |
| -------- | ----------- | --------------------------------------- | ------------------------------------------------------ |
| `bt`     | Between     | Value is between two bounds (inclusive) | `{ Field: "Price", Operator: "bt", Value: "10, 100" }` |
| `nb`     | Not Between | Value is NOT between two bounds         | `{ Field: "Price", Operator: "nb", Value: "10, 100" }` |

> **Note**: Between operator values must be comma-separated: `"lowerBound, upperBound"`

### Set Operators

| Operator | Name   | Description                      | Example                                                                 |
| -------- | ------ | -------------------------------- | ----------------------------------------------------------------------- |
| `in`     | In     | Value is in a list of values     | `{ Field: "Status", Operator: "in", Value: "Active, Pending, Review" }` |
| `nin`    | Not In | Value is NOT in a list of values | `{ Field: "Status", Operator: "nin", Value: "Deleted, Archived" }`      |

> **Note**: Multiple values must be comma-separated: `"value1, value2, value3"`

### Null Operators

| Operator | Name        | Description          | Example                                              |
| -------- | ----------- | -------------------- | ---------------------------------------------------- |
| `nu`     | Is Null     | Property is null     | `{ Field: "DeletedAt", Operator: "nu", Value: "" }`  |
| `nn`     | Is Not Null | Property is not null | `{ Field: "ApprovedAt", Operator: "nn", Value: "" }` |

> **Note**: The `Value` property is ignored for null operators.

### String Operators

| Operator | Name         | Description                                     | Example                                                           |
| -------- | ------------ | ----------------------------------------------- | ----------------------------------------------------------------- |
| `cn`     | Contains     | String contains the value (case-insensitive)    | `{ Field: "Name", Operator: "cn", Value: "laptop" }`              |
| `nc`     | Not Contains | String does NOT contain the value               | `{ Field: "Description", Operator: "nc", Value: "discontinued" }` |
| `bw`     | Begins With  | String starts with the value (case-insensitive) | `{ Field: "Code", Operator: "bw", Value: "PRD" }`                 |
| `ew`     | Ends With    | String ends with the value (case-insensitive)   | `{ Field: "Email", Operator: "ew", Value: "@company.com" }`       |
| `like`   | Like         | Pattern matching (% wildcards stripped)         | `{ Field: "Name", Operator: "like", Value: "%phone%" }`           |

> **Note**: All string operators are **case-insensitive**. The `like` operator removes `%` wildcards and performs a contains operation.

### Date Operators

#### Absolute Date Operators

| Operator | Name           | Description                 | Example                                              |
| -------- | -------------- | --------------------------- | ---------------------------------------------------- |
| `dtd`    | Date Today     | Date equals today (UTC)     | `{ Field: "CreatedAt", Operator: "dtd", Value: "" }` |
| `dyd`    | Date Yesterday | Date equals yesterday (UTC) | `{ Field: "CreatedAt", Operator: "dyd", Value: "" }` |

> **Note**: Value is ignored for these operators.

#### Relative Date Range Operators

| Operator | Name          | Description                                | Example                                               |
| -------- | ------------- | ------------------------------------------ | ----------------------------------------------------- |
| `d7d`    | Last 7 Days   | Date is within last 7 days from now        | `{ Field: "CreatedAt", Operator: "d7d", Value: "" }`  |
| `d30d`   | Last 30 Days  | Date is within last 30 days from now       | `{ Field: "UpdatedAt", Operator: "d30d", Value: "" }` |
| `mtd`    | Month to Date | Date is from start of current month to now | `{ Field: "OrderDate", Operator: "mtd", Value: "" }`  |
| `ytd`    | Year to Date  | Date is from start of current year to now  | `{ Field: "OrderDate", Operator: "ytd", Value: "" }`  |

> **Note**: Value is ignored for these operators.

#### Dynamic Date Range Operators

| Operator | Name          | Description                        | Example                                                  |
| -------- | ------------- | ---------------------------------- | -------------------------------------------------------- |
| `dlmn`   | Last N Months | Date is within last N months       | `{ Field: "CreatedAt", Operator: "dlmn", Value: "3" }`   |
| `dnm`    | Next N Months | Date is at least N months from now | `{ Field: "ExpiryDate", Operator: "dnm", Value: "6" }`   |
| `dlnw`   | Last N Weeks  | Date is before N weeks ago         | `{ Field: "CompletedAt", Operator: "dlnw", Value: "2" }` |
| `dnw`    | Next N Weeks  | Date is at least N weeks from now  | `{ Field: "DueDate", Operator: "dnw", Value: "4" }`      |
| `dlny`   | Last N Years  | Date is before N years ago         | `{ Field: "FoundedDate", Operator: "dlny", Value: "5" }` |
| `dny`    | Next N Years  | Date is at least N years from now  | `{ Field: "ContractEnd", Operator: "dny", Value: "2" }`  |

> **Note**: Value must be an integer representing the number of months/weeks/years.

## Nested Property Filtering

The library supports filtering on nested properties using dot notation:

```csharp
var filter = new Filter
{
    Field = "Category.Name",      // Access nested property
    Operator = "eq",
    Value = "Electronics"
};

// Also works with deeper nesting
var deepFilter = new Filter
{
    Field = "Order.Customer.Country.Name",
    Operator = "eq",
    Value = "Indonesia"
};
```

## Multiple Filters (AND Logic)

When multiple filters are provided, they are combined using `AND` logic:

```csharp
var filters = new List<Filter>
{
    new Filter { Field = "Status", Operator = "eq", Value = "Active" },
    new Filter { Field = "Price", Operator = "gt", Value = "100" },
    new Filter { Field = "Name", Operator = "cn", Value = "laptop" }
};

// Results in: WHERE Status = 'Active' AND Price > 100 AND Name LIKE '%laptop%'
```

## Nullable Type Support

All date operators support nullable `DateTimeOffset?` properties. For nullable properties:

- The operator first checks if the value exists (`HasValue`)
- Then applies the comparison to the underlying value
- Returns `false` if the property is null

## Usage Example

```csharp
var paginationQuery = new PaginationQuery
{
    Filters = new List<Filter>
    {
        // Active products
        new Filter { Field = "Status", Operator = "eq", Value = "Active" },

        // Price between 100 and 1000
        new Filter { Field = "Price", Operator = "bt", Value = "100, 1000" },

        // In Electronics or Computers category
        new Filter { Field = "Category.Name", Operator = "in", Value = "Electronics, Computers" },

        // Created in last 30 days
        new Filter { Field = "CreatedAt", Operator = "d30d", Value = "" },

        // Not deleted
        new Filter { Field = "DeletedAt", Operator = "nu", Value = "" }
    },
    Pagination = new Pagination { Page = 1, PageSize = 20 }
};

var result = await expressionBuilder.BuildPaginationQuery(paginationQuery, dbContext.Products.AsQueryable());
```

## Error Handling

| Error                                                             | Cause                                                       |
| ----------------------------------------------------------------- | ----------------------------------------------------------- |
| `ArgumentException: Property 'X' not found`                       | Filter field references a non-existent property             |
| `ArgumentException: Operator 'X' is not supported`                | Unknown operator code used                                  |
| `ArgumentException: BETWEEN operator requires exactly two values` | Between operator without exactly two comma-separated values |

## Related Documentation

- [ExpressionBuilder Class](./03-expression-builder.md)
- [Type Conversion](./09-type-conversion.md)
- [Usage Examples](./10-examples.md)
