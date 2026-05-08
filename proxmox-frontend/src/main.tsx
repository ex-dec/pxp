import "@/lib/immer";

import { StrictMode, Suspense } from "react";
import { createRoot } from "react-dom/client";
import { RouterProvider } from "react-router";
import { NuqsAdapter } from "nuqs/adapters/react-router/v7";
import { QueryCache, QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { ReactQueryDevtools } from "@tanstack/react-query-devtools";
import { Toaster, toast } from "sonner";

import "./index.css";
import { AppRouter } from "./routing/Routes";
import { ThemeProvider } from "./provider/ThemeProvider";
import { TranslationProvider } from "./provider/TranslationProvider";
import TokenService from "./api/services/TokenService";

// Migrate token from localStorage to cookies (one-time, backward compatibility)
TokenService.migrateFromLocalStorage();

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
      const msg = (error as { message?: string })?.message;
      toast.error(msg ?? "An error occurred while fetching data. Please try again.");
    }
  })
});

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <ThemeProvider defaultTheme="light" storageKey="ui-theme">
      <QueryClientProvider client={queryClient}>
        <ReactQueryDevtools initialIsOpen={false} />
        <TranslationProvider>
          <NuqsAdapter>
            <Suspense fallback={null}>
              <RouterProvider router={AppRouter} />
            </Suspense>
            <Toaster position="top-center" />
          </NuqsAdapter>
        </TranslationProvider>
      </QueryClientProvider>
    </ThemeProvider>
  </StrictMode>
);
