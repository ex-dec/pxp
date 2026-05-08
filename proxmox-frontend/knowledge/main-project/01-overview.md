# React TypeScript Project Overview

## Technology Stack

This documentation covers the implementation patterns for React TypeScript projects using the following technology stack:

| Technology           | Version | Purpose                                     |
| -------------------- | ------- | ------------------------------------------- |
| React                | 19.x    | UI library                                  |
| TypeScript           | 5.8.x   | Type-safe JavaScript                        |
| Vite                 | 7.x     | Build tool and dev server                   |
| TailwindCSS          | 4.x     | Utility-first CSS framework                 |
| React Router         | 7.x     | Client-side routing                         |
| TanStack React Query | 5.x     | Server state management                     |
| Zustand              | 5.x     | Client state management                     |
| React Hook Form      | 7.x     | Form handling                               |
| Zod                  | 4.x     | Schema validation (via @sindika/validation) |
| shadcn/ui            | -       | UI component library                        |

## Internal Libraries

The project uses two internal company libraries:

### @sindika/query-toolkit

A wrapper around TanStack React Query that provides:

- Type-safe repository factory pattern (`createRepository`)
- Standardized hooks for CRUD operations
- Pagination and infinite scroll support
- Cache invalidation utilities

### @sindika/validation

A validation library built on Zod that provides:

- Fluent schema building API
- Integration with react-hook-form via resolver
- Localized error messages
- Field metadata support (labels, placeholders, hints)

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                         main.tsx                                │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │                    Providers Layer                       │   │
│  │  ThemeProvider → QueryClientProvider → TranslationProvider│  │
│  │  → BreadcrumbProvider → NuqsAdapter → RouterProvider     │   │
│  └─────────────────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                      Routing Layer                              │
│  AppRouting → AppProtectedRoutes → Module Routes                │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                      Module Layer                               │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐     │
│  │   Pages     │  │  Partials   │  │       Core          │     │
│  │  (views)    │  │ (components)│  │ (schema, columns)   │     │
│  └─────────────┘  └─────────────┘  └─────────────────────┘     │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                      Data Layer                                 │
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────────────┐     │
│  │   Hooks     │  │ Repositories│  │    API Layer        │     │
│  │(useQuery*)  │─▶│(CRUD + extra)│─▶│  (AxiosSingleton)  │     │
│  └─────────────┘  └─────────────┘  └─────────────────────┘     │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│                      State Layer                                │
│  ┌─────────────────────┐  ┌─────────────────────────────────┐  │
│  │   Zustand Stores    │  │      React Query Cache          │  │
│  │ (client state)      │  │      (server state)             │  │
│  └─────────────────────┘  └─────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘
```

## Key Patterns

### Repository Pattern

All API calls go through repositories created with `createRepository`. This provides:

- Type-safe CRUD operations
- Consistent error handling
- Centralized API configuration

### Module-Based Architecture

Features are organized into modules with:

- **pages/**: Route-level components
- **partials/**: Reusable module-specific components
- **core/**: Schemas, column definitions, slices

### Form Handling

Forms use a layered approach:

1. Schema definition with `@sindika/validation`
2. Form state with `useSindikaForm` hook
3. Field registration with `registerWithSchema`
4. Server error integration

### Global Modal System

Modals are managed via Zustand store:

- `openModal(name, props)` to show
- `closeModal()` to hide
- Stack-based navigation with `goBack()`

## Key Dependencies

```json
{
  "dependencies": {
    "@sindika/query-toolkit": "^0.1.0",
    "@sindika/validation": "^0.8.4",
    "@tanstack/react-query": "^5.x",
    "@tanstack/react-table": "^8.x",
    "axios": "^1.x",
    "react": "^19.x",
    "react-hook-form": "^7.x",
    "react-intl": "^7.x",
    "react-router": "^7.x",
    "sonner": "^2.x",
    "tailwindcss": "^4.x",
    "zod": "^4.x",
    "zustand": "^5.x"
  }
}
```

## Documentation Structure

This documentation is organized into the following sections:

1. **Overview** (this file) - Introduction and architecture
2. **Project Setup** - Initial configuration
3. **Project Structure** - Directory organization
4. **Routing** - Navigation patterns
5. **Providers** - Context providers
6. **State Management** - Zustand stores
7. **API Layer** - HTTP client setup
8. **Repository Pattern** - Data access layer
9. **Hooks** - Custom React hooks
10. **Forms** - Form handling
11. **Modules** - Feature organization
12. **Components** - UI patterns
13. **I18n** - Internationalization
14. **Types** - TypeScript types
15. **Best Practices** - Conventions and standards
