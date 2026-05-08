# Project Structure

This document describes the directory structure and organization patterns for React TypeScript projects.

## Root Directory Structure

```
project-root/
├── .env                    # Environment variables
├── .env.example            # Example environment file
├── .gitignore              # Git ignore rules
├── .prettierrc             # Prettier configuration
├── components.json         # shadcn/ui configuration
├── eslint.config.js        # ESLint configuration
├── index.html              # HTML entry point
├── package.json            # Dependencies and scripts
├── tsconfig.json           # TypeScript base config
├── tsconfig.app.json       # TypeScript app config
├── tsconfig.node.json      # TypeScript node config
├── vite.config.ts          # Vite configuration
├── public/                 # Static assets
│   └── media/              # Images, icons, fonts
└── src/                    # Source code
```

## Source Directory Structure

```
src/
├── api/                    # API layer
│   ├── axios/              # Axios client configuration
│   ├── interceptors/       # Request/response interceptors
│   └── services/           # API services (e.g., TokenService)
│
├── components/             # Shared components
│   ├── ui/                 # shadcn/ui primitive components
│   ├── data-grid/          # Data table components
│   ├── input-field/        # Form field components
│   ├── layout/             # Layout components
│   ├── modal/              # Modal system
│   ├── toolbar/            # Toolbar components
│   └── [component-name]/   # Other shared components
│
├── config/                 # Application configuration
│   └── appConfig.ts        # Environment config
│
├── constants/              # Application constants
│   ├── AppConstants.ts     # Global constants
│   ├── RouteConstants.ts   # Route path constants
│   └── FilterConstants.ts  # Filter/query constants
│
├── hooks/                  # Custom React hooks
│   ├── useQueryToolkit.ts  # Query hooks factory
│   ├── useSindikaForm.ts   # Form handling hook
│   └── [hook-name].ts      # Other custom hooks
│
├── i18n/                   # Internationalization
│   ├── config.tsx          # Language configuration
│   ├── types.ts            # i18n types
│   └── messages/           # Translation files
│       ├── en.json         # English messages
│       └── id.json         # Indonesian messages
│
├── lib/                    # Utility libraries
│   ├── utils.ts            # General utilities
│   ├── Date.ts             # Date utilities
│   ├── Filter.ts           # Filter utilities
│   ├── immer.ts            # Immer setup
│   └── table/              # Table utilities
│
├── modules/                # Feature modules
│   ├── auth/               # Authentication module
│   ├── dashboard/          # Dashboard module
│   ├── administration/     # Administration module
│   └── [module-name]/      # Other feature modules
│
├── provider/               # Context providers
│   ├── ThemeProvider.tsx   # Theme context
│   ├── TranslationProvider.tsx
│   └── SindikaFormProvider.tsx
│
├── repository/             # Data repositories
│   ├── repositories.ts     # Repository registry
│   ├── auth/               # Auth repository
│   ├── user/               # User repository
│   └── [entity-name]/      # Entity repositories
│
├── routing/                # Routing configuration
│   ├── Routes.ts           # Router creation
│   ├── TypedRoutes.ts      # Type-safe route helper
│   ├── AppRouting.tsx      # Route definitions
│   ├── AppProtectedRoutes.tsx
│   └── AppIndexRoute.tsx
│
├── stores/                 # Zustand stores
│   ├── AppStore.ts         # Global app store
│   ├── CreateSelectors.ts  # Selector factory
│   ├── CreateStoreContext.tsx
│   ├── ModalStores.ts      # Modal slice
│   └── [slice-name].ts     # Other slices
│
├── types/                  # TypeScript types
│   ├── [entity-name]/      # Entity-specific types
│   │   ├── [Entity]Request.ts
│   │   ├── [Entity]Response.ts
│   │   └── [Entity]PaginatedResponse.ts
│   └── tanstack.d.ts       # TanStack type extensions
│
├── index.css               # Global styles
├── main.tsx                # Application entry
└── vite-env.d.ts           # Vite type declarations
```

## Module Structure

Each feature module follows this internal structure:

```
modules/[module-name]/
├── [ModuleName]Routes.tsx          # Module route definitions
└── submodules/                     # Feature submodules
    └── [feature-name]/
        ├── core/                   # Core logic
        │   ├── schema/             # Form validation schemas
        │   │   └── Create[Entity]Schema.ts
        │   ├── columns/            # Table column definitions
        │   │   └── [Entity]Columns.tsx
        │   └── slice/              # Module-specific Zustand slice
        │       └── [Entity]Slice.ts
        ├── pages/                  # Route-level components
        │   ├── [Entity]ListPage.tsx
        │   ├── [Entity]CreatePage.tsx
        │   └── [Entity]DetailPage.tsx
        └── partials/               # Reusable components
            ├── button/             # Action buttons
            ├── modal/              # Modal dialogs
            ├── data-grid/          # Data tables
            ├── select/             # Select fields
            └── column-content/     # Table cell renderers
```

## Component Organization

### UI Components (components/ui/)

Base UI components from shadcn/ui:

```
components/ui/
├── button.tsx
├── dialog.tsx
├── dropdown-menu.tsx
├── input.tsx
├── label.tsx
├── select.tsx
├── table.tsx
└── ...
```

### Input Field Components (components/input-field/)

Form field components integrated with react-hook-form:

```
components/input-field/
├── BaseInputProps.ts           # Shared props interface
├── InputFieldLabel.tsx         # Label wrapper component
├── RHFInputField.tsx           # Text input
├── RHFSelectField.tsx          # Select dropdown
├── RHFComboboxField.tsx        # Combobox with search
├── RHFCheckboxField.tsx        # Checkbox
├── RHFNumericInputField.tsx    # Number input
├── RHFMoneyInputField.tsx      # Currency input
├── RHFTextAreaField.tsx        # Textarea
├── RHFDatePickerField.tsx      # Date picker
└── ...
```

### Data Grid Components (components/data-grid/)

Table components built on TanStack Table:

```
components/data-grid/
├── DataGridInner.tsx           # Main container
├── DataGridTable.tsx           # Table renderer
├── DataGridToolbar.tsx         # Search and actions
├── DataGridPagination.tsx      # Pagination controls
├── DataGridColumnHeader.tsx    # Column header with sort
├── DataGridLoader.tsx          # Loading skeleton
└── DataGridEmpty.tsx           # Empty state
```

## Type Organization

Types are organized by entity in the `types/` folder:

```
types/
├── user/
│   ├── UserCreateRequest.ts    # Create payload
│   ├── UserUpdateRequest.ts    # Update payload
│   ├── UserResponse.ts         # Single entity response
│   └── UserPaginatedResponse.ts # List response
├── role/
│   ├── RoleCreateRequest.ts
│   └── RoleResponse.ts
└── [entity-name]/
    └── ...
```

## Repository Organization

Repositories are organized by entity:

```
repository/
├── repositories.ts             # Central registry
├── auth/
│   ├── authRepository.ts       # SSO authentication
│   └── authManualRepository.ts # Manual login
├── user/
│   └── userRepository.ts
└── [entity-name]/
    └── [entity]Repository.ts
```

## Naming Conventions

### Files

| Type         | Convention                       | Example               |
| ------------ | -------------------------------- | --------------------- |
| Components   | PascalCase                       | `UserListPage.tsx`    |
| Hooks        | camelCase with `use` prefix      | `useSindikaForm.ts`   |
| Types        | PascalCase                       | `UserResponse.ts`     |
| Constants    | PascalCase                       | `RouteConstants.ts`   |
| Utilities    | camelCase                        | `utils.ts`            |
| Schemas      | PascalCase with Schema suffix    | `CreateUserSchema.ts` |
| Repositories | camelCase with Repository suffix | `userRepository.ts`   |

### Folders

| Type       | Convention | Example                |
| ---------- | ---------- | ---------------------- |
| Modules    | kebab-case | `user-management/`     |
| Components | kebab-case | `input-field/`         |
| Submodules | kebab-case | `role-administration/` |
| Partials   | kebab-case | `column-content/`      |

### Code

| Type             | Convention              | Example                 |
| ---------------- | ----------------------- | ----------------------- |
| Components       | PascalCase              | `UserListPage`          |
| Functions        | camelCase               | `handleSubmit`          |
| Constants        | UPPER_SNAKE_CASE        | `VITE_BACKEND_BASE_URL` |
| Types/Interfaces | PascalCase              | `UserResponse`          |
| Hooks            | camelCase with `use`    | `useSindikaForm`        |
| Contexts         | PascalCase with Context | `ThemeProviderContext`  |
