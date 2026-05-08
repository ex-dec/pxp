# Project Setup

This document covers the initial setup and configuration of a React TypeScript project using company standards.

## Creating a New Project

### 1. Initialize Vite Project

```bash
# Create new Vite project with React and TypeScript
npx -y create-vite@latest ./ --template react-ts

# Install dependencies
yarn install
```

### 2. Install Core Dependencies

```bash
# UI and Styling
yarn add tailwindcss @tailwindcss/vite tailwind-merge clsx class-variance-authority

# Routing
yarn add react-router

# State Management
yarn add zustand @tanstack/react-query immer

# Forms and Validation
yarn add react-hook-form @hookform/resolvers zod
yarn add @sindika/query-toolkit @sindika/validation

# UI Components (Radix primitives)
yarn add @radix-ui/react-dialog @radix-ui/react-dropdown-menu @radix-ui/react-select
yarn add @radix-ui/react-popover @radix-ui/react-tooltip @radix-ui/react-checkbox
yarn add @radix-ui/react-label @radix-ui/react-slot @radix-ui/react-tabs

# Utilities
yarn add axios js-cookie date-fns lucide-react sonner nuqs react-intl
```

### 3. Install Dev Dependencies

```bash
yarn add -D @types/node @types/react @types/react-dom @types/js-cookie
yarn add -D @tanstack/react-query-devtools
yarn add -D eslint eslint-plugin-react-hooks eslint-plugin-react-refresh
yarn add -D prettier prettier-plugin-tailwindcss
yarn add -D typescript typescript-eslint
```

## Configuration Files

### vite.config.ts

```typescript
import path from "path";
import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      "@": path.resolve(__dirname, "./src")
    }
  }
});
```

### tsconfig.json

```json
{
  "files": [],
  "references": [{ "path": "./tsconfig.app.json" }, { "path": "./tsconfig.node.json" }],
  "compilerOptions": {
    "baseUrl": ".",
    "paths": {
      "@/*": ["./src/*"]
    }
  }
}
```

### tsconfig.app.json

```json
{
  "compilerOptions": {
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.app.tsbuildinfo",
    "target": "ES2022",
    "useDefineForClassFields": true,
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "skipLibCheck": true,

    "moduleResolution": "bundler",
    "allowImportingTsExtensions": true,
    "verbatimModuleSyntax": true,
    "moduleDetection": "force",
    "noEmit": true,
    "jsx": "react-jsx",

    "strict": true,
    "noUnusedLocals": true,
    "noUnusedParameters": true,
    "erasableSyntaxOnly": false,
    "noFallthroughCasesInSwitch": true,
    "noUncheckedSideEffectImports": true,

    "baseUrl": ".",
    "paths": {
      "@/*": ["./src/*"]
    }
  },
  "include": ["src"]
}
```

### components.json (shadcn/ui)

```json
{
  "$schema": "https://ui.shadcn.com/schema.json",
  "style": "new-york",
  "rsc": false,
  "tsx": true,
  "tailwind": {
    "config": "",
    "css": "src/index.css",
    "baseColor": "neutral",
    "cssVariables": true,
    "prefix": ""
  },
  "aliases": {
    "components": "@/components",
    "utils": "@/lib/utils",
    "ui": "@/components/ui",
    "lib": "@/lib",
    "hooks": "@/hooks"
  },
  "iconLibrary": "lucide"
}
```

### .prettierrc

```json
{
  "semi": true,
  "tabWidth": 2,
  "printWidth": 100,
  "singleQuote": false,
  "trailingComma": "none",
  "plugins": ["prettier-plugin-tailwindcss"]
}
```

### eslint.config.js

```javascript
import js from "@eslint/js";
import globals from "globals";
import reactHooks from "eslint-plugin-react-hooks";
import reactRefresh from "eslint-plugin-react-refresh";
import tseslint from "typescript-eslint";

export default tseslint.config(
  { ignores: ["dist"] },
  {
    extends: [js.configs.recommended, ...tseslint.configs.recommended],
    files: ["**/*.{ts,tsx}"],
    languageOptions: {
      ecmaVersion: 2020,
      globals: globals.browser
    },
    plugins: {
      "react-hooks": reactHooks,
      "react-refresh": reactRefresh
    },
    rules: {
      ...reactHooks.configs.recommended.rules,
      "react-refresh/only-export-components": ["warn", { allowConstantExport: true }]
    }
  }
);
```

## Environment Variables

### .env.example

```env
VITE_BACKEND_BASE_URL=http://localhost:8080/api
```

### src/config/appConfig.ts

```typescript
interface AppConfig {
  VITE_BACKEND_BASE_URL: string;
}

declare global {
  interface Window {
    __APP_CONFIG__?: AppConfig;
  }
}

// Runtime config takes precedence over build-time env
const runtimeConfig = window.__APP_CONFIG__;

export const appConfig: AppConfig = {
  VITE_BACKEND_BASE_URL:
    runtimeConfig?.VITE_BACKEND_BASE_URL || import.meta.env.VITE_BACKEND_BASE_URL || ""
};
```

> **Note**: Runtime config (`window.__APP_CONFIG__`) allows configuration injection at deployment time without rebuilding.

## index.html

```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <link rel="icon" type="image/svg+xml" href="/vite.svg" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Application Name</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

## Setting Up shadcn/ui

After configuration, install UI components:

```bash
# Initialize shadcn/ui
npx shadcn@latest init

# Add commonly used components
npx shadcn@latest add button dialog dropdown-menu input label select
npx shadcn@latest add table tabs tooltip popover checkbox
npx shadcn@latest add card form scroll-area separator skeleton
```

## NPM Scripts

Add these scripts to `package.json`:

```json
{
  "scripts": {
    "dev": "vite",
    "build": "tsc -b && vite build",
    "tsc": "tsc -b",
    "pretty": "prettier --write \"./**/*.{js,jsx,mjs,cjs,ts,tsx,json}\"",
    "lint": "eslint .",
    "preview": "vite preview"
  }
}
```

## Initial src/lib/utils.ts

```typescript
import { twMerge } from "tailwind-merge";
import { clsx, type ClassValue } from "clsx";

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export const toAbsoluteUrl = (pathname: string): string => {
  const baseUrl = import.meta.env.BASE_URL;
  if (baseUrl && baseUrl !== "/") {
    return import.meta.env.BASE_URL + pathname;
  }
  return pathname;
};
```

## Enabling Immer

Create `src/lib/immer.ts`:

```typescript
import { enableMapSet } from "immer";
enableMapSet();
```

Import in `main.tsx` before other imports:

```typescript
import "@/lib/immer";
```
