import type { BaseResponse, RequestParam } from "@sindika/query-toolkit";
import { createRepository } from "@sindika/query-toolkit";
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";
import type { UserResponse } from "@/types/user/UserResponse";

export const userRepository = createRepository()({
  collection: "api/v1/user",
  http: AxiosSingleton.getInstance(),
  extraMethods: ({ http, collection }) => ({
    getList: (_: RequestParam<Record<string, never>, Record<string, never>>) =>
      http
        .get<BaseResponse<UserResponse[]>>(`${collection}`)
        .then((e) => e.data),
    create: ({ body }: RequestParam<{ email: string; password: string }, Record<string, never>>) =>
      http
        .post<BaseResponse<UserResponse>>(`${collection}`, { data: body })
        .then((e) => e.data),
    updateRole: ({ pathParam, body }: RequestParam<{ role: string }, { id: string }>) =>
      http
        .patch<BaseResponse<UserResponse>>(`${collection}/${pathParam.id}/role`, { data: body })
        .then((e) => e.data)
  })
});

export type UserRepository = typeof userRepository;
