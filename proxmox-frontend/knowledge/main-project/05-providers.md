# Providers

This document covers the provider hierarchy and context patterns used in the application.

## Provider Hierarchy

The application uses a nested provider structure in `main.tsx`:

```typescript
import "@/lib/immer";

import { toast, Toaster } from "sonner";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";

import "./index.css";
import "./components/keenicons/assets/styles.css";
import { RouterProvider } from "react-router";
import { NuqsAdapter } from "nuqs/adapters/react-router/v7";
import { QueryCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";

import { AppRouter } from "./routing/Routes";
import { ThemeProvider } from "./provider/ThemeProvider";
import { BreadcrumbProvider } from "./hooks/useBreadcrumbContext";
import { TranslationProvider } from "./provider/TranslationProvider";
import { ReactQueryDevtools } from "@tanstack/react-query-devtools";

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: false,
      refetchOnWindowFocus: false,
      staleTime: 0
    }
  },
  queryCache: new QueryCache({
    onError: (error) => {
      toast.error(error.message ?? "An error occurred while fetching data. Please try again.");
    }
  })
});

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <ThemeProvider defaultTheme="light" storageKey="ui-theme">
      <QueryClientProvider client={queryClient}>
        <ReactQueryDevtools initialIsOpen={false} />
        <TranslationProvider>
          <BreadcrumbProvider>
            <NuqsAdapter>
              <RouterProvider router={AppRouter} />
              <Toaster position="top-center" />
            </NuqsAdapter>
          </BreadcrumbProvider>
        </TranslationProvider>
      </QueryClientProvider>
    </ThemeProvider>
  </StrictMode>
);
```

## ThemeProvider

Manages light/dark theme with localStorage persistence:

```typescript
// src/provider/ThemeProvider.tsx
import { useState, useEffect, useContext, createContext } from "react";

type ThemeProviderProps = {
  storageKey?: string;
  defaultTheme?: Theme;
  children: React.ReactNode;
};

type ThemeProviderState = {
  theme: Theme;
  setTheme: (theme: Theme) => void;
};

type Theme = "system" | "light" | "dark";

const initialState: ThemeProviderState = {
  theme: "system",
  setTheme: () => null
};

const ThemeProviderContext = createContext<ThemeProviderState>(initialState);

export function ThemeProvider({
  children,
  defaultTheme = "system",
  storageKey = "vite-ui-theme",
  ...props
}: ThemeProviderProps) {
  const [theme, setTheme] = useState<Theme>(() => defaultTheme);

  useEffect(() => {
    const root = window.document.documentElement;
    root.classList.remove("light", "dark");

    if (theme === "system") {
      const systemTheme = window.matchMedia("(prefers-color-scheme: dark)").matches
        ? "dark"
        : "light";
      root.classList.add(systemTheme);
      return;
    }

    root.classList.add(theme);
  }, [theme]);

  const value = {
    theme,
    setTheme: (theme: Theme) => {
      localStorage.setItem(storageKey, theme);
      setTheme(theme);
    }
  };

  return (
    <ThemeProviderContext.Provider {...props} value={value}>
      {children}
    </ThemeProviderContext.Provider>
  );
}

export const useTheme = () => {
  const context = useContext(ThemeProviderContext);

  if (context === undefined) {
    throw new Error("useTheme must be used within a ThemeProvider");
  }

  return context;
};
```

### Usage

```typescript
import { useTheme } from "@/provider/ThemeProvider";

const { theme, setTheme } = useTheme();

// Toggle theme
setTheme(theme === "dark" ? "light" : "dark");
```

## TranslationProvider

Manages internationalization with react-intl:

```typescript
// src/provider/TranslationProvider.tsx
import { IntlProvider } from "react-intl";
import { useState, useEffect, useContext, createContext, type PropsWithChildren } from "react";

import { getData, setData } from "@/lib/LocalStorage";
import type { TLanguage, ITranslationProviderProps } from "@/i18n/types";
import { I18N_LANGUAGES, I18N_CONFIG_KEY, I18N_DEFAULT_LANGUAGE } from "@/i18n/config";

const getInitialLanguage = (): TLanguage => {
  const urlParams = new URLSearchParams(window.location.search);
  const langParam = urlParams.get("lang");

  if (langParam) {
    const matchedLanguage = I18N_LANGUAGES.find((lang) => lang.code === langParam);
    if (matchedLanguage) {
      setData(I18N_CONFIG_KEY, matchedLanguage.code);
      return matchedLanguage;
    }
  }

  const langCode = getData(I18N_CONFIG_KEY);
  const matchedLanguage = I18N_LANGUAGES.find((lang) => lang.code === langCode);
  return matchedLanguage ?? I18N_DEFAULT_LANGUAGE;
};

const initialProps: ITranslationProviderProps = {
  isRTL: () => false,
  changeLanguage: (_: TLanguage) => {},
  currentLanguage: getInitialLanguage()
};

const TranslationsContext = createContext<ITranslationProviderProps>(initialProps);

export const useLanguage = () => useContext(TranslationsContext);

const I18NProvider = ({ children }: PropsWithChildren) => {
  const { currentLanguage } = useLanguage();

  return (
    <IntlProvider
      locale={currentLanguage.code}
      messages={currentLanguage.messages}
      defaultLocale={currentLanguage.code}
    >
      {children}
    </IntlProvider>
  );
};

export const TranslationProvider = ({ children }: PropsWithChildren) => {
  const [currentLanguage, setCurrentLanguage] = useState<TLanguage>(() => getInitialLanguage());

  const changeLanguage = (language: TLanguage) => {
    setData(I18N_CONFIG_KEY, language.code);
    setCurrentLanguage(language);
  };

  const isRTL = () => {
    return currentLanguage.direction === "rtl";
  };

  useEffect(() => {
    document.documentElement.setAttribute("dir", currentLanguage.direction);
  }, [currentLanguage]);

  return (
    <TranslationsContext.Provider
      value={{
        isRTL,
        changeLanguage,
        currentLanguage
      }}
    >
      <I18NProvider>{children}</I18NProvider>
    </TranslationsContext.Provider>
  );
};
```

### Usage

```typescript
import { useLanguage } from "@/provider/TranslationProvider";
import { useIntl } from "react-intl";

const { currentLanguage, changeLanguage } = useLanguage();
const { formatMessage } = useIntl();

// Get translated message
const title = formatMessage({ id: "ADMINISTRATION.ROLE.LIST.PAGE.TITLE" });

// Change language
changeLanguage(I18N_LANGUAGES[1]); // Switch to English
```

## SindikaFormProvider

Wraps forms with schema and server error context:

```typescript
// src/provider/SindikaFormProvider.tsx
import type { SindikaSchema } from "@sindika/validation";
import { useContext, createContext, type ReactNode } from "react";
import {
  FormProvider,
  type FieldPath,
  useFormContext,
  type FieldValues,
  type UseFormReturn
} from "react-hook-form";

import type { RegisterWithSchemaReturn } from "@/hooks/useSindikaForm";
import type { BaseResponse } from "@sindika/query-toolkit";

interface SindikaFormContextValue<
  TFieldValues extends FieldValues,
  TDetailData = unknown,
  TMetadata = unknown
> {
  serverError: BaseResponse["error"];
  schema: SindikaSchema<TFieldValues, TMetadata>;
  detail?: TDetailData;
}

const SindikaFormContext = createContext<SindikaFormContextValue<FieldValues, unknown> | undefined>(
  undefined
);

export function useSindikaFormContext<
  TFieldValues extends FieldValues,
  TDetailData = unknown,
  TMetadata = unknown
>() {
  const formContext = useFormContext<TFieldValues>();
  const sindikaContext = useContext(SindikaFormContext);

  if (!sindikaContext) {
    throw new Error("useSindikaFormContext must be used within a SindikaFormProvider");
  }

  const registerWithSchema = <TFieldName extends FieldPath<TFieldValues>>(
    name: TFieldName
  ): RegisterWithSchemaReturn<TFieldValues, TFieldName, TMetadata> => {
    return {
      name,
      control: formContext.control,
      serverError: sindikaContext.serverError,
      schema: sindikaContext.schema as SindikaSchema<TFieldValues, TMetadata>
    };
  };

  return {
    ...formContext,
    registerWithSchema,
    serverError: sindikaContext.serverError,
    schema: sindikaContext.schema as SindikaSchema<TFieldValues, TMetadata>,
    detail: sindikaContext.detail as TDetailData | undefined
  };
}

export function SindikaFormProvider<
  TFieldValues extends FieldValues,
  TDetailData = unknown,
  TMetadata = unknown
>({
  schema,
  children,
  serverError,
  detail,
  ...form
}: {
  children: ReactNode;
  serverError: BaseResponse["error"];
  schema: SindikaSchema<TFieldValues, TMetadata>;
  detail?: TDetailData;
} & UseFormReturn<TFieldValues>) {
  return (
    <FormProvider {...form}>
      <SindikaFormContext.Provider value={{ schema, serverError, detail }}>
        {children}
      </SindikaFormContext.Provider>
    </FormProvider>
  );
}
```

### Usage

```typescript
import { useSindikaForm } from "@/hooks/useSindikaForm";
import { SindikaFormProvider } from "@/provider/SindikaFormProvider";
import { RHFInputField } from "@/components/input-field/RHFInputField";

const MyForm = () => {
  const form = useSindikaForm<MyFormValues>({
    schema: mySchema,
    defaultValues: { name: "" }
  });

  return (
    <SindikaFormProvider {...form}>
      <form onSubmit={form.handleSubmit(onSubmit)}>
        <RHFInputField {...form.registerWithSchema("name")} />
      </form>
    </SindikaFormProvider>
  );
};
```

## BreadcrumbProvider

Manages dynamic breadcrumb labels:

```typescript
// src/hooks/useBreadcrumbContext.tsx
import { useLocation } from "react-router";
import React, { useState, useContext, createContext } from "react";

export interface BreadcrumbData {
  [routePath: string]: {
    label: string;
    isLoading?: boolean;
  };
}

interface BreadcrumbContextType {
  breadcrumbData: BreadcrumbData;
  setBreadcrumbData: (path: string, data: { label: string; isLoading?: boolean }) => void;
}

const BreadcrumbContext = createContext<BreadcrumbContextType | undefined>(undefined);

export function BreadcrumbProvider({ children }: { children: React.ReactNode }) {
  const [breadcrumbData, setBreadcrumbDataState] = useState<BreadcrumbData>({});

  const setBreadcrumbData = (path: string, data: { label: string; isLoading?: boolean }) => {
    setBreadcrumbDataState((prev) => ({
      ...prev,
      [path]: data
    }));
  };

  return (
    <BreadcrumbContext.Provider value={{ breadcrumbData, setBreadcrumbData }}>
      {children}
    </BreadcrumbContext.Provider>
  );
}

export function useBreadcrumbData(label: string, isLoading = false) {
  const { setBreadcrumbData } = useBreadcrumbContext();
  const { pathname } = useLocation();

  React.useEffect(() => {
    setBreadcrumbData(pathname, { label, isLoading });
  }, [pathname, label, isLoading, setBreadcrumbData]);
}

export function useBreadcrumbContext() {
  const context = useContext(BreadcrumbContext);
  if (!context) {
    throw new Error("useBreadcrumbContext must be used within a BreadcrumbProvider");
  }
  return context;
}
```

### Usage

```typescript
// In detail page components
import { useBreadcrumbData } from "@/hooks/useBreadcrumbContext";

const UserDetailPage = () => {
  const { data, isLoading } = useOne({ resource: "user", ... });

  // Set dynamic breadcrumb label
  useBreadcrumbData(data?.name ?? "Loading...", isLoading);

  return <div>...</div>;
};
```

## QueryClient Configuration

The QueryClient is configured with sensible defaults:

```typescript
const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: false, // Don't retry failed requests
      refetchOnWindowFocus: false, // Don't refetch on focus
      staleTime: 0 // Data is stale immediately
    }
  },
  queryCache: new QueryCache({
    onError: (error) => {
      // Global error toast for all query errors
      toast.error(error.message ?? "An error occurred while fetching data.");
    }
  })
});
```

## NuqsAdapter

Enables URL state management with nuqs:

```typescript
import { NuqsAdapter } from "nuqs/adapters/react-router/v7";

<NuqsAdapter>
  <RouterProvider router={AppRouter} />
</NuqsAdapter>
```

### Usage in Components

```typescript
import { useQueryState } from "nuqs";

const [search, setSearch] = useQueryState("search");
const [page, setPage] = useQueryState("page", { defaultValue: "1" });
```
