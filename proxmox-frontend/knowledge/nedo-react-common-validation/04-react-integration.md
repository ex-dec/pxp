# React Integration

The library is designed to work seamlessly with React applications, particularly with **React Hook Form**.

## React Hook Form

We provide a specialized resolver `sindikaSchemaResolver` that adapts our standard schema for React Hook Form.

### Setup

First, ensure you have the dependencies:

```bash
npm install react-hook-form @sindika/validation
```

### Usage Example

```typescript
import { useForm } from "react-hook-form";
// Import the resolver
import { sindikaSchemaResolver } from "@sindika/validation/react-hook-form";
// Import validators
import { object, string, number } from "@sindika/validation";

// 1. Define your schema
const schema = object()
  .shape({
    email: string()
      .email()
      .required()
      .label("Email Address") // Label used in error messages
      .compile(),
    password: string()
      .min(8)
      .required()
      .label("Password")
      .compile(),
    age: number()
      .min(18)
      .optional()
      .label("Age")
      .compile()
  })
  .compile();

export const HelperForm = () => {
  const {
    register,
    handleSubmit,
    formState: { errors }
  } = useForm({
    // 2. Connect the resolver
    resolver: sindikaSchemaResolver(schema),
  });

  const onSubmit = (data: any) => {
    console.log("Valid data:", data);
  };

  return (
    <form onSubmit={handleSubmit(onSubmit)}>
      <div>
        <label>Email</label>
        <input {...register("email")} />
        {/* Error messages are automatically mapped */}
        {errors.email && (
          <span className="error">{errors.email.message}</span>
        )}
      </div>

      <div>
        <label>Password</label>
        <input type="password" {...register("password")} />
        {errors.password && (
          <span className="error">{errors.password.message}</span>
        )}
      </div>

       <div>
        <label>Age</label>
        <input type="number" {...register("age", { valueAsNumber: true })} />
        {errors.age && (
          <span className="error">{errors.age.message}</span>
        )}
      </div>

      <button type="submit">Submit</button>
    </form>
  );
};
```

## Field Labels

One of the key features of this library is the ability to define human-readable labels directly in the schema using `.label()`.

```typescript
const schema = string().required().label("User Profile Name").compile();
```

When validation fails, the error context will include this label, allowing generic error messages to be formatted nicely (e.g., "User Profile Name is required" instead of "field is required").

## Nested Objects

React Hook Form handles nested paths (dot notation) automatically. Our resolver maps nested validation errors correctly to `errors.address.city`.

```typescript
const schema = object().shape({
  address: object().shape({
    city: string().required().compile()
  }).compile()
}).compile();

// In Component:
<input {...register("address.city")} />
{errors.address?.city && <span>{errors.address.city.message}</span>}
```
