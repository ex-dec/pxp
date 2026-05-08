# Nedo React Common Validation - Introduction

**Nedo React Common Validation** is a comprehensive TypeScript validation library designed for React applications at Sindika. It follows modern best practices, providing type-safe, modular, and extensive validation rules while adhering to Sindika's error handling standards.

## Key Features

- **🛡️ Type-Safe**: Built with TypeScript for full type inference and safety.
- **🧩 Modular**: Import only what you need (tree-shakable).
- **🏗️ Standard Schema**: Compliant with [`standard-schema`](https://github.com/standard-schema/standard-schema) v1.
- **⚛️ React Ready**: Seamless integration with React Hook Form.
- **🌍 Comprehensive**: Rules for Strings, Numbers, Dates, Files, Images, IPs, Phone Numbers, Locations, and Money.
- **📝 Standardized Errors**: Uses Sindika's standard error codes (`VAL-XXX-XXX`).

## Installation

```bash
npm install @sindika/validation
# or
yarn add @sindika/validation
```

## Quick Start

### Basic Usage

```typescript
import { string, number, object } from "@sindika/validation";

// 1. Define a schema
const userSchema = object()
  .shape({
    username: string().min(3).max(20).required().compile(),
    email: string().email().required().compile(),
    age: number().min(18).optional().compile(),
  })
  .compile();

// 2. Validate data
const result = userSchema["~standard"].validate({
  username: "johndoe",
  email: "john@example.com",
  age: 25,
});

// 3. Handle result
if (result.issues) {
  console.error("Validation failed:", result.issues);
} else {
  console.log("Valid data:", result.value);
}
```

### With React Hook Form

```typescript
import { useForm } from "react-hook-form";
import { sindikaSchemaResolver } from "@sindika/validation/react-hook-form";
import { object, string } from "@sindika/validation";

const schema = object()
  .shape({
    email: string().email().required().compile(),
  })
  .compile();

export const LoginForm = () => {
  const { register, handleSubmit, formState: { errors } } = useForm({
    resolver: sindikaSchemaResolver(schema),
  });

  const onSubmit = (data) => console.log(data);

  return (
    <form onSubmit={handleSubmit(onSubmit)}>
      <input {...register("email")} />
      {errors.email && <span>{errors.email.message}</span>}
      <button type="submit">Submit</button>
    </form>
  );
};
```
