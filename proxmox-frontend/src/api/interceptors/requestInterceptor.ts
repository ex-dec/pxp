import type { InternalAxiosRequestConfig } from "axios";
import TokenService from "../services/TokenService";

export const requestInterceptor = (config: InternalAxiosRequestConfig): InternalAxiosRequestConfig => {
  const token = TokenService.getAccessToken();

  if (token) {
    config.headers = config.headers ?? {};
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
};

export const requestInterceptorError = (error: unknown) => Promise.reject(error);
