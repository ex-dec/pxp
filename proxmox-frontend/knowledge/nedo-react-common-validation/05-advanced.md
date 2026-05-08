# Advanced Usage

## Transformers

Transformers allow you to modify the input data _before_ it gets validated. This is useful for sanitizing inputs.

```typescript
const schema = string()
  .trim() // Removes whitespace
  .lowercase() // Converts to lowercase
  .email() // Validates email format
  .compile();
```

If the input is `"  User@Example.com  "`, it will be transformed to `"user@example.com"` before the email check validation runs, and the final output value will be the transformed string.

## Custom Conditional Checks

You can add arbitrary custom validation logic using `.check()`.

```typescript
const schema = string()
  .check((value, context) => {
    if (value === "illegalsvalue") {
      context.addIssue({
        code: "custom_error",
        message: "This value is forbidden",
      });
    }
  })
  .compile();
```

## Extending Schemas

You can extend existing object schemas (pattern depends on specific implementation details, but generally involves creating new builders with merged shapes). _Note: The core library uses a Builder pattern, so typically you compose schemas by defining functions or reusing schema definitions._

## Type Inference Details

The library uses conditional types to explicitly handle `optional` and `nullable` states.

```typescript
type User = InferOutput<typeof userSchema>;
```

If you use `.default()`, the type will be inferred as the base type (not undefined), provided the default value matches the type.

## Direct Validation (Without React Hook Form)

You can use the schema directly in any JavaScript/TypeScript context (Node.js backend, utility scripts, etc.).

```typescript
const result = schema["~standard"].validate(data);

if (result.issues) {
  // Handle errors
  result.issues.forEach((issue) => {
    console.log(issue.message, issue.path);
  });
} else {
  // Use data
  const validData = result.value;
}
```
