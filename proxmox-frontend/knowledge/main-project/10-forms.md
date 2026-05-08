# Forms

This document covers form handling patterns using `@sindika/validation` for schema definition and the BaseForm/CreateForm/UpdateForm component pattern.

## Overview

Form handling follows a structured pattern:

1. **Schema Definition** - Using `@sindika/validation` for validation rules
2. **BaseForm Component** - Reusable form fields using `useSindikaFormContext`
3. **CreateForm Component** - Wrapper for creating new entities
4. **UpdateForm Component** - Wrapper for editing with data loading
5. **DetailForm Component** - Wrapper for read-only view with disabled fields
6. **SindikaFormProvider** - Context for schema and error propagation

## File Structure

```
modules/[module]/submodules/[feature]/
├── core/
│   └── schema/
│       └── [Entity]Schema.ts       # Validation schema
├── partials/
│   └── form/
│       ├── [Entity]BaseForm.tsx    # Reusable form fields
│       ├── [Entity]CreateForm.tsx  # Create form wrapper
│       ├── [Entity]UpdateForm.tsx  # Update form wrapper
│       └── [Entity]DetailForm.tsx  # Detail view (read-only)
└── pages/
    ├── [Entity]CreatePage.tsx      # Page containing CreateForm
    └── [Entity]UpdatePage.tsx      # Page containing UpdateForm
```

## Schema Definition

### Creating a Schema

```typescript
// core/schema/MaterialSchema.ts
import sv from "@sindika/validation";

export const materialSchema = sv
  .object()
  .shape({
    number: sv.string().required().nonEmpty().label("MASTER.MATERIAL.FORM.NUMBER").compile(),

    shortText: sv.string().required().nonEmpty().label("MASTER.MATERIAL.FORM.SHORT_TEXT").compile(),

    longText: sv.string().required().nonEmpty().label("MASTER.MATERIAL.FORM.LONG_TEXT").compile(),

    materialGroupId: sv
      .string()
      .required()
      .nonEmpty()
      .label("MASTER.MATERIAL.FORM.MATERIAL_GROUP_ID")
      .compile(),

    materialStatus: sv
      .string()
      .required()
      .nonEmpty()
      .label("MASTER.MATERIAL.FORM.MATERIAL_STATUS")
      .compile(),

    uom: sv.string().required().nonEmpty().label("MASTER.MATERIAL.FORM.UOM").compile()
  })
  .compile();
```

### Schema Patterns

```typescript
import sv from "@sindika/validation";

// Required string
sv.string().required().nonEmpty().label("FORM.FIELD_NAME").compile();

// Optional string (nullable)
sv.string().optional().label("FORM.FIELD_NAME").compile();

// Number
sv.number().required().min(0).label("FORM.QUANTITY").compile();

// Email
sv.string().required().email().label("FORM.EMAIL").compile();

// Select/Reference (ID field)
sv.string().required().nonEmpty().label("FORM.CATEGORY_ID").compile();

// Boolean
sv.boolean().optional().label("FORM.IS_ACTIVE").compile();
```

## BaseForm Component

The BaseForm is a reusable component containing only the form fields. It uses `useSindikaFormContext` to access the form state.

```typescript
// partials/form/MaterialBaseForm.tsx
import { RHFInputField } from "@/components/input-field/RHFInputField";
import { RHFTextAreaField } from "@/components/input-field/RHFTextAreaField";
import { RHFToggleGroupButtonField } from "@/components/input-field/RHFToggleGroupButtonField";
import { useSindikaFormContext } from "@/provider/SindikaFormProvider";
import type { MaterialRequest } from "@/types/material/MaterialRequest";
import SelectMaterialMaterialGroupField from "../select/SelectMaterialMaterialGroupField";

export default function MaterialBaseForm({
  isLoading,
  disabled
}: {
  isLoading?: boolean;
  disabled?: boolean;
}) {
  const form = useSindikaFormContext<MaterialRequest>();

  return (
    <div className="grid grid-cols-1 md:grid-cols-3">
      <div className="space-y-1">
        <RHFInputField
          {...form.registerWithSchema("number")}
          isLoading={isLoading}
          disabled={disabled}
        />
        <RHFInputField
          {...form.registerWithSchema("shortText")}
          isLoading={isLoading}
          disabled={disabled}
        />
        <RHFInputField
          {...form.registerWithSchema("materialType")}
          isLoading={isLoading}
          disabled={disabled}
        />
        <SelectMaterialMaterialGroupField
          isFetching={isLoading}
          disabled={disabled}
        />
        <RHFInputField
          {...form.registerWithSchema("uom")}
          isLoading={isLoading}
          disabled={disabled}
        />
      </div>

      <RHFTextAreaField
        {...form.registerWithSchema("longText")}
        className="md:h-[33.75rem]"
        isLoading={isLoading}
        disabled={disabled}
      />

      <div className="space-y-1">
        <RHFToggleGroupButtonField
          {...form.registerWithSchema("materialStatus")}
          type="single"
          disabled={disabled}
          isLoading={isLoading}
          items={[
            { content: "Aktif", value: "Active" },
            { content: "Non Aktif", value: "nonActive" }
          ]}
        />
      </div>
    </div>
  );
}
```

### Key Points

- Uses `useSindikaFormContext<TRequest>()` to access form
- Accepts `isLoading` and `disabled` props for loading states
- Uses `registerWithSchema("fieldName")` for field registration
- Layout is handled within BaseForm

## CreateForm Component

The CreateForm wraps BaseForm with create mutation logic.

```typescript
// partials/form/MaterialCreateForm.tsx
import { useCreate, useInvalidation } from "@/hooks/useQueryToolkit";
import { useSindikaForm } from "@/hooks/useSindikaForm";
import { useIntl } from "react-intl";
import { toast } from "sonner";
import { SindikaFormProvider } from "@/provider/SindikaFormProvider";
import { Form } from "@/components/ui/form";
import { Button, SubmitButton } from "@/components/ui/button";
import { Link, useNavigate } from "react-router";
import type { MaterialRequest } from "@/types/material/MaterialRequest";
import { materialSchema } from "../../core/schema/MaterialSchema";
import MaterialBaseForm from "./MaterialBaseForm";

const MaterialCreateForm = () => {
  const { formatMessage } = useIntl();
  const invalidation = useInvalidation();
  const navigate = useNavigate();

  // 1. Initialize form with schema
  const form = useSindikaForm<MaterialRequest>({
    schema: materialSchema,
    defaultValues: {}
  });

  // 2. Setup create mutation
  const { mutate, isPending } = useCreate({
    resource: "material",
    selectMethod: "create",
    mutationOptions: {
      onError: (error) => {
        toast.error(error.message);
        form.setServerError(error.error);
      },
      onSuccess: (data) => {
        toast.success(data.message);
        invalidation.invalidatePagination({
          resource: "material",
          selectMethod: "getListPagination"
        });
        navigate("..");
      }
    }
  });

  // 3. Handle form submission
  const handleSubmit = async (val: MaterialRequest) => {
    mutate({ body: val });
  };

  // 4. Render form with provider
  return (
    <SindikaFormProvider {...form}>
      <Form onSubmit={form.handleSubmit(handleSubmit)}>
        <MaterialBaseForm />
        <div className="flex justify-end gap-2 pt-5">
          <Button type="button" variant="outline" asChild>
            <Link to="..">{formatMessage({ id: "GLOBAL.BUTTON.CANCEL" })}</Link>
          </Button>
          <SubmitButton type="submit" isLoading={isPending}>
            {formatMessage({ id: "GLOBAL.BUTTON.SAVE" })}
          </SubmitButton>
        </div>
      </Form>
    </SindikaFormProvider>
  );
};

export default MaterialCreateForm;
```

### CreateForm Pattern

1. Initialize form with `useSindikaForm` and schema
2. Setup `useCreate` mutation with error/success handlers
3. Define `handleSubmit` that calls mutation
4. Wrap with `SindikaFormProvider`
5. Use `Form` component with `handleSubmit`
6. Include `BaseForm` and action buttons

## UpdateForm Component

The UpdateForm loads existing data and handles updates.

```typescript
// partials/form/MaterialUpdateForm.tsx
import { useInvalidation, useOne, useUpdate } from "@/hooks/useQueryToolkit";
import { useSindikaForm } from "@/hooks/useSindikaForm";
import { useIntl } from "react-intl";
import { toast } from "sonner";
import { SindikaFormProvider } from "@/provider/SindikaFormProvider";
import { Form } from "@/components/ui/form";
import { Button, SubmitButton } from "@/components/ui/button";
import { Link, useLocation, useNavigate, useParams } from "react-router";
import { useEffect } from "react";
import { useBreadcrumbContext } from "@/hooks/useBreadcrumbContext";
import { materialSchema } from "../../core/schema/MaterialSchema";
import type { MaterialRequest } from "@/types/material/MaterialRequest";
import type { MaterialResponse } from "@/types/material/MaterialResponse";
import MaterialBaseForm from "./MaterialBaseForm";

export default function MaterialUpdateForm() {
  const { formatMessage } = useIntl();
  const invalidation = useInvalidation();
  const { pathname } = useLocation();
  const navigate = useNavigate();
  const { id } = useParams();
  const { setBreadcrumbData } = useBreadcrumbContext();

  // 1. Fetch existing data
  const detailQuery = useOne({
    resource: "material",
    selectMethod: "getSingle",
    queryOptions: { enabled: !!id },
    params: { pathParam: { id: id! } }
  });

  const data = detailQuery.data?.data;

  // 2. Initialize form with fetched data
  const form = useSindikaForm<MaterialRequest, MaterialResponse>({
    schema: materialSchema,
    values: data
      ? {
          number: data.number,
          shortText: data.shortText,
          materialType: data.materialType,
          materialGroupId: data.materialGroupId,
          uom: data.uom,
          longText: data.longText,
          materialStatus: data.materialStatus
        }
      : undefined
  });

  // 3. Update breadcrumb and set detail when data loads
  useEffect(() => {
    if (detailQuery.isSuccess) {
      setBreadcrumbData(pathname, {
        label: data?.number ?? "Loading...",
        isLoading: false
      });
      form.setDetail(data);
    }
  }, [detailQuery.isSuccess]);

  // 4. Setup update mutation
  const { mutate, isPending } = useUpdate({
    resource: "material",
    selectMethod: "update",
    mutationOptions: {
      onError: (error) => {
        toast.error(error.message);
        form.setServerError(error.error);
      },
      onSuccess: (data) => {
        toast.success(data.message);
        invalidation.invalidatePagination({
          resource: "material",
          selectMethod: "getListPagination"
        });
        navigate("../..");
      }
    }
  });

  // 5. Handle form submission with ID
  const handleSubmit = async (val: MaterialRequest) => {
    if (!id) {
      toast.error("ID is not found");
      return;
    }

    mutate({
      pathParam: { id },
      body: val
    });
  };

  // 6. Render form with loading state
  return (
    <SindikaFormProvider {...form}>
      <Form onSubmit={form.handleSubmit(handleSubmit)}>
        <MaterialBaseForm isLoading={detailQuery.isFetching} />
        <div className="flex justify-end gap-2 pt-5">
          <Button type="button" variant="outline" asChild>
            <Link to="../..">{formatMessage({ id: "GLOBAL.BUTTON.CANCEL" })}</Link>
          </Button>
          <SubmitButton type="submit" isLoading={isPending}>
            {formatMessage({ id: "GLOBAL.BUTTON.SAVE" })}
          </SubmitButton>
        </div>
      </Form>
    </SindikaFormProvider>
  );
}
```

### UpdateForm Pattern

1. Get `id` from `useParams()`
2. Fetch existing data with `useOne`
3. Initialize form with `values` mapped from response
4. Set breadcrumb and detail in `useEffect`
5. Setup `useUpdate` mutation
6. Pass `isLoading={detailQuery.isFetching}` to BaseForm
7. Include `pathParam: { id }` in mutation

## DetailForm Component

The DetailForm displays data in read-only mode. It's like UpdateForm but with `disabled={true}` on BaseForm and no submit functionality.

```typescript
// partials/form/MaterialDetailForm.tsx
import { useOne } from "@/hooks/useQueryToolkit";
import { useSindikaForm } from "@/hooks/useSindikaForm";
import { SindikaFormProvider } from "@/provider/SindikaFormProvider";
import { Form } from "@/components/ui/form";
import { Button } from "@/components/ui/button";
import { Link, useLocation, useParams } from "react-router";
import { useEffect } from "react";
import { useIntl } from "react-intl";
import { useBreadcrumbContext } from "@/hooks/useBreadcrumbContext";
import { materialSchema } from "../../core/schema/MaterialSchema";
import type { MaterialRequest } from "@/types/material/MaterialRequest";
import type { MaterialResponse } from "@/types/material/MaterialResponse";
import MaterialBaseForm from "./MaterialBaseForm";

export default function MaterialDetailForm() {
  const { formatMessage } = useIntl();
  const { pathname } = useLocation();
  const { id } = useParams();
  const { setBreadcrumbData } = useBreadcrumbContext();

  // 1. Fetch existing data
  const detailQuery = useOne({
    resource: "material",
    selectMethod: "getSingle",
    queryOptions: { enabled: !!id },
    params: { pathParam: { id: id! } }
  });

  const data = detailQuery.data?.data;

  // 2. Initialize form with fetched data (read-only)
  const form = useSindikaForm<MaterialRequest, MaterialResponse>({
    schema: materialSchema,
    values: data
      ? {
          number: data.number,
          shortText: data.shortText,
          materialType: data.materialType,
          materialGroupId: data.materialGroupId,
          uom: data.uom,
          longText: data.longText,
          materialStatus: data.materialStatus
        }
      : undefined
  });

  // 3. Update breadcrumb when data loads
  useEffect(() => {
    if (detailQuery.isSuccess) {
      setBreadcrumbData(pathname, {
        label: data?.number ?? "Loading...",
        isLoading: false
      });
      form.setDetail(data);
    }
  }, [detailQuery.isSuccess]);

  // 4. Render form as read-only (no submit handler needed)
  return (
    <SindikaFormProvider {...form}>
      <Form>
        {/* Key difference: disabled={true} makes all fields read-only */}
        <MaterialBaseForm
          isLoading={detailQuery.isFetching}
          disabled={true}
        />
        <div className="flex justify-end gap-2 pt-5">
          <Button type="button" variant="outline" asChild>
            <Link to="..">{formatMessage({ id: "GLOBAL.BUTTON.BACK" })}</Link>
          </Button>
          {/* Optional: Add edit button that navigates to update page */}
          <Button type="button" asChild>
            <Link to="../update">{formatMessage({ id: "GLOBAL.BUTTON.EDIT" })}</Link>
          </Button>
        </div>
      </Form>
    </SindikaFormProvider>
  );
}
```

### DetailForm Pattern

1. Get `id` from `useParams()`
2. Fetch existing data with `useOne`
3. Initialize form with `values` mapped from response
4. **No mutation needed** - read-only view
5. Pass `disabled={true}` to BaseForm
6. Include "Back" button and optional "Edit" button
7. Form has no `onSubmit` handler

### Key Differences from UpdateForm

| Aspect              | UpdateForm     | DetailForm                |
| ------------------- | -------------- | ------------------------- |
| BaseForm `disabled` | `false`        | `true`                    |
| Mutation            | `useUpdate`    | None                      |
| Submit button       | Yes            | No                        |
| Edit button         | No             | Yes (navigates to update) |
| Form `onSubmit`     | `handleSubmit` | None                      |

## Server Error Handling

Server errors are automatically handled via `setServerError`:

```typescript
onError: (error) => {
  toast.error(error.message); // Show toast
  form.setServerError(error.error); // Set field-level errors
};
```

Field-level errors display automatically in RHF components.

## Form Field Components

| Component                       | Use Case                     |
| ------------------------------- | ---------------------------- |
| `RHFInputField`                 | Text, email, password inputs |
| `RHFTextAreaField`              | Multi-line text              |
| `RHFSelectField`                | Static select dropdown       |
| `RHFToggleGroupButtonField`     | Toggle button group          |
| `RHFNumericInputField`          | Number inputs                |
| `RHFMoneyInputField`            | Currency inputs              |
| `RHFSingleDatePickerInputField` | Date picker                  |
| `RHFFileDropzoneField`          | File upload                  |
| `RHFPaginationComboboxField`    | Paginated searchable select  |

## Custom Select Field

For entity-specific select fields:

```typescript
// partials/select/SelectMaterialMaterialGroupField.tsx
import { RHFPaginationComboboxField } from "@/components/input-field/RHFPaginationComboboxField";
import { useSindikaFormContext } from "@/provider/SindikaFormProvider";
import type { MaterialRequest } from "@/types/material/MaterialRequest";

interface SelectMaterialMaterialGroupFieldProps {
  isFetching?: boolean;
  disabled?: boolean;
}

export default function SelectMaterialMaterialGroupField({
  isFetching,
  disabled
}: SelectMaterialMaterialGroupFieldProps) {
  const form = useSindikaFormContext<MaterialRequest>();

  return (
    <RHFPaginationComboboxField
      {...form.registerWithSchema("materialGroupId")}
      resource="materialGroup"
      selectMethod="getListPagination"
      labelKey="name"
      valueKey="id"
      isLoading={isFetching}
      disabled={disabled}
    />
  );
}
```

## Type Definitions

```typescript
// types/material/MaterialRequest.ts
export interface MaterialRequest {
  number: string;
  shortText: string;
  longText: string;
  materialType: string;
  materialGroupId: string;
  materialStatus: string;
  uom: string;
}

// types/material/MaterialResponse.ts
export interface MaterialResponse {
  id: string;
  number: string;
  shortText: string;
  longText: string;
  materialType: string;
  materialGroupId: string;
  materialGroupName: string;
  materialStatus: string;
  uom: string;
}
```

## Best Practices

1. **Separate concerns** - BaseForm handles fields, Create/UpdateForm handle logic
2. **Reuse BaseForm** - Same fields for create and update
3. **Type the forms** - Use `useSindikaForm<TRequest, TResponse?>` with types
4. **Handle loading states** - Pass `isLoading` to BaseForm in UpdateForm
5. **Use values over reset** - In UpdateForm, use `values` prop instead of `reset()`
6. **Set detail for reference** - Call `form.setDetail(data)` for access in fields
7. **Invalidate after mutations** - Always invalidate pagination after success
8. **Navigate on success** - Use relative paths (`..` or `../..`)
