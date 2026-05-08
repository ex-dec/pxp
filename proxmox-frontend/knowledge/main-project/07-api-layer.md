# API Layer

This document covers the API layer implementation including Axios configuration, interceptors, and token management.

## Overview

The API layer consists of:

- **AxiosSingleton**: Factory for Axios instances with interceptors
- **Request Interceptors**: Add authentication headers
- **Response Interceptors**: Handle errors and auth redirects
- **TokenService**: Manage authentication tokens in cookies

## AxiosSingleton

### AxiosSingleton.ts

```typescript
// src/api/axios/AxiosSingleton.ts
import type { AxiosInstance, AxiosResponse } from "axios";
import { requestInterceptor, requestInterceptorError } from "../interceptors/requestInterceptor";
import {
  responseInterceptor,
  createResponseInterceptorError,
  createResponseNoAuthInterceptorError,
  responseNoAuthInterceptor
} from "../interceptors/responseInterceptor";
import axios from "axios";
import { appConfig } from "@/config/appConfig";

class AxiosSingleton {
  private static instance: AxiosInstance;
  private static noAuthInstance: AxiosInstance;

  private constructor() {}

  /**
   * Standard authenticated instance (singleton)
   */
  static getInstance(baseURL?: string): AxiosInstance {
    if (!AxiosSingleton.instance) {
      AxiosSingleton.instance = axios.create({
        baseURL: baseURL ?? appConfig.VITE_BACKEND_BASE_URL
      });
      AxiosSingleton.initializeInterceptors(AxiosSingleton.instance);
    }
    return AxiosSingleton.instance;
  }

  /**
   * No-auth instance for public endpoints (singleton)
   */
  static getNoAuthInstance(baseURL?: string): AxiosInstance {
    if (!AxiosSingleton.noAuthInstance) {
      AxiosSingleton.noAuthInstance = axios.create({
        baseURL: baseURL ?? appConfig.VITE_BACKEND_BASE_URL
      });
      AxiosSingleton.initializeNoAuthInterceptors(AxiosSingleton.noAuthInstance);
    }
    return AxiosSingleton.noAuthInstance;
  }

  /**
   * FormData instance for file uploads (new instance each call)
   */
  static formDataInstance(baseURL?: string): AxiosInstance {
    const newInstance = axios.create({
      baseURL: baseURL ?? appConfig.VITE_BACKEND_BASE_URL,
      headers: {
        "X-CSRF-TOKEN": "",
        "Content-Type": "multipart/form-data"
      }
    });
    AxiosSingleton.initializeInterceptors(newInstance);
    return newInstance;
  }

  /**
   * Octet-stream instance for binary downloads (new instance each call)
   */
  static octetStreamInstance(baseURL?: string): AxiosInstance {
    const newInstance = axios.create({
      baseURL: baseURL ?? appConfig.VITE_BACKEND_BASE_URL,
      headers: {
        "X-CSRF-TOKEN": "",
        "Content-Type": "application/json",
        accept: "application/octet-stream, application/json"
      }
    });
    AxiosSingleton.initializeInterceptors(newInstance);
    return newInstance;
  }

  /**
   * New JSON instance (new instance each call)
   */
  static newInstance(baseURL?: string): AxiosInstance {
    const newInstance = axios.create({
      baseURL: baseURL ?? appConfig.VITE_BACKEND_BASE_URL,
      headers: {
        "Content-Type": "application/json"
      }
    });
    AxiosSingleton.initializeInterceptors(newInstance);
    return newInstance;
  }

  private static initializeNoAuthInterceptors(instance: AxiosInstance): void {
    instance.interceptors.request.use(requestInterceptor, requestInterceptorError);

    const responseInterceptorError = createResponseNoAuthInterceptorError(instance);
    instance.interceptors.response.use(
      (response: AxiosResponse) => responseNoAuthInterceptor(response, instance),
      responseInterceptorError
    );
  }

  private static initializeInterceptors(instance: AxiosInstance): void {
    instance.interceptors.request.use(requestInterceptor);

    const responseInterceptorError = createResponseInterceptorError(instance);
    instance.interceptors.response.use(
      (response) => responseInterceptor(response, instance),
      responseInterceptorError
    );
  }
}

export { AxiosSingleton };
```

## Request Interceptor

### requestInterceptor.ts

```typescript
// src/api/interceptors/requestInterceptor.ts
import type { AxiosRequestConfig } from "axios";
import TokenService from "../services/TokenService";

export const requestInterceptor = <T extends AxiosRequestConfig>(config: T): T => {
  const [token, roleActive] = TokenService.getAccessTokenAndCurrentRole();

  if (token) {
    config.headers = {
      ...config.headers,
      Authorization: token,
      "X-Role-Active": roleActive
    };
  }
  return config;
};

export const requestInterceptorError = (error: any) => Promise.reject(error);
```

## Response Interceptor

### responseInterceptor.ts

```typescript
// src/api/interceptors/responseInterceptor.ts
import type { AxiosError, AxiosInstance, AxiosResponse } from "axios";

import TokenService from "../services/TokenService";
import type { BaseResponse } from "@sindika/query-toolkit";
import { AppConstants } from "@/constants/AppConstants";

const redirectToLoginPage = () => {
  // Save current role for restoration after login
  const prevRole = TokenService.getCurrentRole();
  if (prevRole) sessionStorage.setItem(AppConstants.PREV_ROLE, prevRole);

  // Save current URL for redirect after login
  sessionStorage.setItem(
    AppConstants.REDIRECT_AFTER_LOGIN,
    window.location.pathname + window.location.search
  );

  TokenService.clearAuthData();
  window.location.href = "/auth";
};

export const responseInterceptor = async (
  response: AxiosResponse,
  _: AxiosInstance
): Promise<AxiosResponse> => {
  // Handle 401 in response body (some APIs return 200 with error in body)
  if (!response.data.success && response.data.httpStatusCode === 401) {
    redirectToLoginPage();
  }

  return response;
};

export const responseNoAuthInterceptor = async (
  response: AxiosResponse,
  _axiosInstance: AxiosInstance
): Promise<AxiosResponse> => {
  const originalRequest = response.config as any;

  if (!response.data.success) {
    if (!originalRequest._retry) {
      originalRequest._retry = true;
    }
  }

  return response;
};

export const createResponseInterceptorError = (_: AxiosInstance) => {
  return async (error: AxiosError<BaseResponse<unknown>>) => {
    if (error.response?.status === 401) {
      redirectToLoginPage();
    }

    // Transform error to standardized format
    const failedResult: BaseResponse<unknown> = {
      success: false,
      error: error.response?.data.error ?? [],
      code: error.response?.data.code ?? error.code ?? "UNEXPECTED",
      message: error.response?.data.message ?? error.message ?? "Unexpected error"
    };

    return Promise.reject(failedResult);
  };
};

export const createResponseNoAuthInterceptorError = (_axiosInstance: AxiosInstance) => {
  return async (error: AxiosError<BaseResponse<unknown>>) => {
    const originalRequest = error.config as any;

    if (error.response?.status === 401) {
      originalRequest._retry = true;
    }

    const failedResult: BaseResponse<unknown> = {
      success: false,
      message: error.response?.data.message ?? error.message ?? "Unexpected error",
      code: error.response?.data.code ?? error.code ?? "UNEXPECTED",
      error: error.response?.data.error ?? []
    };

    return Promise.reject(failedResult);
  };
};
```

## Token Service

### TokenService.ts

```typescript
// src/api/services/TokenService.ts
import Cookies from "js-cookie";

class TokenService {
  private static ACCESS_TOKEN = "accessToken";
  private static CURRENT_ROLE = "currentRole";
  private static ID_TOKEN = "idToken";
  private static MANUAL_LOGIN = "manualLogin";

  static setAccessToken({
    idToken,
    accessToken,
    currentRole,
    manualLogin
  }: {
    idToken: string;
    accessToken: string;
    currentRole: string;
    manualLogin?: boolean;
  }) {
    Cookies.set(this.ACCESS_TOKEN, accessToken);
    Cookies.set(this.CURRENT_ROLE, currentRole);
    Cookies.set(this.ID_TOKEN, idToken);

    if (manualLogin) {
      Cookies.set(this.MANUAL_LOGIN, `${manualLogin}`);
    }
  }

  static getIsCookieExist(): boolean {
    const exist =
      !!Cookies.get(this.ACCESS_TOKEN) &&
      !!Cookies.get(this.CURRENT_ROLE) &&
      !!Cookies.get(this.ID_TOKEN);

    const manualExist =
      !!Cookies.get(this.ACCESS_TOKEN) &&
      !!Cookies.get(this.CURRENT_ROLE) &&
      !!Cookies.get(this.MANUAL_LOGIN);

    return exist || manualExist;
  }

  static getAccessTokenAndCurrentRole(): [undefined | string, undefined | string] {
    const token = this.getAccessToken();
    const role = this.getCurrentRole();
    return [token, role];
  }

  static clearAuthData() {
    Cookies.remove(this.ACCESS_TOKEN);
    Cookies.remove(this.CURRENT_ROLE);
    Cookies.remove(this.ID_TOKEN);
    Cookies.remove(this.MANUAL_LOGIN);
  }

  static getAccessToken() {
    return Cookies.get(this.ACCESS_TOKEN);
  }

  static getCurrentRole() {
    return Cookies.get(this.CURRENT_ROLE);
  }

  static getIdToken() {
    return Cookies.get(this.ID_TOKEN);
  }

  static setCurrentRole(role: string) {
    Cookies.set(this.CURRENT_ROLE, role);
  }
}

export default TokenService;
```

## Configuration

### appConfig.ts

```typescript
// src/config/appConfig.ts
interface AppConfig {
  VITE_BACKEND_BASE_URL: string;
}

declare global {
  interface Window {
    __APP_CONFIG__?: AppConfig;
  }
}

// Runtime config takes precedence (for Docker deployments)
const runtimeConfig = window.__APP_CONFIG__;

export const appConfig: AppConfig = {
  VITE_BACKEND_BASE_URL:
    runtimeConfig?.VITE_BACKEND_BASE_URL || import.meta.env.VITE_BACKEND_BASE_URL || ""
};
```

## Usage Examples

### In Repository

```typescript
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";
import { createRepository } from "@sindika/query-toolkit";

export const userRepository = createRepository<UserRepository>()({
  collection: "user",
  http: AxiosSingleton.getInstance() // Standard authenticated instance
});

export const authRepository = createRepository<AuthRepository>()({
  collection: "auth",
  http: AxiosSingleton.getNoAuthInstance() // No-auth instance for login
});
```

### For File Upload

```typescript
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";

const uploadFile = async (file: File) => {
  const formData = new FormData();
  formData.append("file", file);

  const http = AxiosSingleton.formDataInstance();
  return http.post("/file/upload", formData);
};
```

### For Binary Download

```typescript
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";

const downloadFile = async (fileId: string) => {
  const http = AxiosSingleton.octetStreamInstance();
  return http.get(`/file/download/${fileId}`, {
    responseType: "blob"
  });
};
```

## Error Handling

All API errors are transformed to `BaseResponse` format:

```typescript
interface BaseResponse<T> {
  success: boolean;
  message: string;
  code: string;
  error: ApiError[];
  data?: T;
}

interface ApiError {
  message: string;
  errorDetails?: {
    fieldErrors?: Record<string, FormError[]>;
  };
}

interface FormError {
  code: string;
  message: string;
}
```

This allows consistent error handling across the application:

```typescript
const { mutate } = useCreate({
  resource: "user",
  selectMethod: "create",
  mutationOptions: {
    onError: (error) => {
      toast.error(error.message); // Error already in BaseResponse format
      form.setServerError(error.error); // Field-level errors
    }
  }
});
```
