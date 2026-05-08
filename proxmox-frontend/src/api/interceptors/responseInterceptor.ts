import type { AxiosError, AxiosInstance, AxiosResponse } from "axios";
import type { BaseResponse } from "@sindika/query-toolkit";
import TokenService from "../services/TokenService";
import { AppConstants } from "@/constants/AppConstants";

const redirectToLoginPage = (): void => {
  sessionStorage.setItem(
    AppConstants.REDIRECT_AFTER_LOGIN,
    window.location.pathname + window.location.search
  );
  TokenService.clearAuthData();
  window.location.href = "/auth/login";
};

export const responseInterceptor = async (response: AxiosResponse): Promise<AxiosResponse> => {
  return response;
};

export const createResponseInterceptorError = (_: AxiosInstance) => {
  return async (error: AxiosError<BaseResponse<unknown>>) => {
    if (error.response?.status === 401) {
      redirectToLoginPage();
    }

    const failedResult: BaseResponse<unknown> = {
      success: false,
      error: error.response?.data?.error ?? [],
      code: error.response?.data?.code ?? error.code ?? "UNEXPECTED",
      message: error.response?.data?.message ?? error.message ?? "Unexpected error"
    };

    return Promise.reject(failedResult);
  };
};

export const responseNoAuthInterceptor = async (response: AxiosResponse): Promise<AxiosResponse> => {
  return response;
};

export const createResponseNoAuthInterceptorError = (_: AxiosInstance) => {
  return async (error: AxiosError<BaseResponse<unknown>>) => {
    const failedResult: BaseResponse<unknown> = {
      success: false,
      message: error.response?.data?.message ?? error.message ?? "Unexpected error",
      code: error.response?.data?.code ?? error.code ?? "UNEXPECTED",
      error: error.response?.data?.error ?? []
    };
    return Promise.reject(failedResult);
  };
};
