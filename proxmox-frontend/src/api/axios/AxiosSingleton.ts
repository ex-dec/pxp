import axios, { type AxiosInstance, type AxiosResponse } from "axios";
import { appConfig } from "@/config/appConfig";
import { requestInterceptor, requestInterceptorError } from "../interceptors/requestInterceptor";
import {
  responseInterceptor,
  responseNoAuthInterceptor,
  createResponseInterceptorError,
  createResponseNoAuthInterceptorError
} from "../interceptors/responseInterceptor";

class AxiosSingleton {
  private static instance: AxiosInstance;
  private static noAuthInstance: AxiosInstance;

  private constructor() {}

  /**
   * Standard authenticated instance (singleton).
   * Automatically injects Bearer token via request interceptor.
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
   * No-auth instance for public endpoints (login, register).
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
   * FormData instance for file uploads (new instance each call).
   */
  static formDataInstance(baseURL?: string): AxiosInstance {
    const newInstance = axios.create({
      baseURL: baseURL ?? appConfig.VITE_BACKEND_BASE_URL,
      headers: { "Content-Type": "multipart/form-data" }
    });
    AxiosSingleton.initializeInterceptors(newInstance);
    return newInstance;
  }

  private static initializeInterceptors(instance: AxiosInstance): void {
    instance.interceptors.request.use(requestInterceptor, requestInterceptorError);
    const errorHandler = createResponseInterceptorError(instance);
    instance.interceptors.response.use(
      (response: AxiosResponse) => responseInterceptor(response),
      errorHandler
    );
  }

  private static initializeNoAuthInterceptors(instance: AxiosInstance): void {
    const errorHandler = createResponseNoAuthInterceptorError(instance);
    instance.interceptors.response.use(
      (response: AxiosResponse) => responseNoAuthInterceptor(response),
      errorHandler
    );
  }
}

export { AxiosSingleton };
