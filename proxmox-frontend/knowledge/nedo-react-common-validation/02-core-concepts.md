# Core Concepts

Understanding the architecture of the Nedo Validation library helps in using it effectively.

## Architecture

The library is built around the **Builder Pattern**. Each validator (like `string()`, `number()`) starts as a **SchemaBuilder**. You chain methods to add validation rules, transformers, or metadata. Finally, you call `.compile()` to generate a standardized **Schema** object that can be used for validation.

```mermaid
graph LR
    A[Factory Function] -->|string()| B[SchemaBuilder]
    B -->|.min(5)| B
    B -->|.email()| B
    B -->|.compile()| C[Compiled Schema]
    C -->|~standard.validate()| D[Validation Result]
```

## The `.compile()` Method

**Crucial**: You **MUST** call `.compile()` at the end of your chain.

- The builder accumulates rules but is not a validator itself.
- `.compile()` freezes the configuration and returns the actual schema object compliant with `standard-schema`.
- It can optionally take a `field` name argument to improve error messages.

```typescript
// ❌ INCORRECT
const schema = string().email();

// ✅ CORRECT
const schema = string().email().compile();
```

## Base Validation Rules

All schemas (`string`, `number`, `array`, etc.) share a common set of base rules inherited from `BaseSchema`.

| Method            | Description                                                    |
| ----------------- | -------------------------------------------------------------- |
| `.required()`     | Marks the field as required (cannot be `undefined` or `null`). |
| `.optional()`     | Marks the field as optional (can be `undefined`).              |
| `.nullable()`     | Marks the field as nullable (can be `null`).                   |
| `.default(value)` | Sets a default value if the input is `undefined`.              |
| `.check(fn)`      | Adds a custom conditional check.                               |

### Metadata Methods

These methods don't affect validation logic but are useful for UI generation or documentation within the schema.

| Method               | Description                                                  |
| -------------------- | ------------------------------------------------------------ |
| `.label(text)`       | Human-readable label for the field (used in error messages). |
| `.placeholder(text)` | Placeholder text suggestion.                                 |
| `.hint(text)`        | Helper text or tooltip content.                              |
| `.description(text)` | rigorous description of the field.                           |
| `.example(text)`     | Example value.                                               |

## Type Inference

The library is fully typed. When you compile a schema, TypeScript infers the output type, including optionality and nullability.

```typescript
const schema = string().email().optional().compile();
// Type is inferred as: string | undefined

const schemaReq = string().email().required().compile();
// Type is inferred as: string
```

## Standard Schema Integration

This library implements the [Standard Schema](https://github.com/standard-schema/standard-schema) interface. This means the compiled schema object has a special property `~standard` which contains the `validate` method and vendor metadata.

```typescript
const schema = string().compile();
const result = schema["~standard"].validate("input");
```

This standardization allows the library to plug easily into other tools like React Hook Form (via resolvers) or other validation consumers without writing custom adapters.
