import type { BaseResponse, RequestParam } from "@sindika/query-toolkit";
import { createRepository } from "@sindika/query-toolkit";
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";
import type { LoginRequest } from "@/types/auth/LoginRequest";
import type { LoginResponse } from "@/types/auth/LoginResponse";

/**
 * Backend menggunakan BaseRequest<T> wrapper.
 * Setiap body harus dibungkus: { data: payload }
 */
export const authRepository = createRepository()({
  collection: "api/v1/auth",
  http: AxiosSingleton.getNoAuthInstance(),
  extraMethods: ({ http, collection }) => ({
    login: ({ body }: RequestParam<LoginRequest, Record<string, never>>) =>
      http
        .post<BaseResponse<LoginResponse>>(`${collection}/login`, { data: body })
        .then((e) => e.data)
  })
});

export type AuthRepository = typeof authRepository;
