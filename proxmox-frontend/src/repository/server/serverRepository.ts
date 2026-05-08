import type { BaseResponse, RequestParam } from "@sindika/query-toolkit";
import { createRepository } from "@sindika/query-toolkit";
import { AxiosSingleton } from "@/api/axios/AxiosSingleton";
import type { ServerResponse } from "@/types/server/ServerResponse";
import type { NetworkInfoResponse } from "@/types/server/NetworkInfoResponse";
import type { ServerCreateRequest } from "@/types/server/ServerCreateRequest";
import type { ServerUpdateRequest } from "@/types/server/ServerUpdateRequest";

/**
 * Backend menggunakan BaseRequest<T> wrapper.
 * Endpoint POST harus membungkus body: { data: payload }
 */
export const serverRepository = createRepository()({
  collection: "api/v1/server",
  http: AxiosSingleton.getInstance(),
  extraMethods: ({ http, collection }) => ({
    getList: (_: RequestParam<Record<string, never>, Record<string, never>>) =>
      http
        .get<BaseResponse<ServerResponse[]>>(`${collection}`)
        .then((e) => e.data),
    create: ({ body }: RequestParam<ServerCreateRequest, Record<string, never>>) =>
      http
        .post<BaseResponse<ServerResponse>>(`${collection}`, { data: body })
        .then((e) => e.data),
    update: ({ pathParam, body }: RequestParam<ServerUpdateRequest, { id: string }>) =>
      http
        .put<BaseResponse<ServerResponse>>(`${collection}/${pathParam.id}`, { data: body })
        .then((e) => e.data),
    delete: ({ pathParam }: RequestParam<Record<string, never>, { id: string }>) =>
      http
        .delete<BaseResponse<ServerResponse>>(`${collection}/${pathParam.id}`)
        .then((e) => e.data),
    start: ({ pathParam }: RequestParam<Record<string, never>, { id: string }>) =>
      http
        .post<BaseResponse<ServerResponse>>(`${collection}/${pathParam.id}/start`, {})
        .then((e) => e.data),
    stop: ({ pathParam }: RequestParam<Record<string, never>, { id: string }>) =>
      http
        .post<BaseResponse<ServerResponse>>(`${collection}/${pathParam.id}/stop`, {})
        .then((e) => e.data),
    restart: ({ pathParam }: RequestParam<Record<string, never>, { id: string }>) =>
      http
        .post<BaseResponse<ServerResponse>>(`${collection}/${pathParam.id}/restart`, {})
        .then((e) => e.data),
    resetPassword: ({ pathParam, body }: RequestParam<{ username: string; newPassword: string }, { id: string }>) =>
      http
        .post<BaseResponse<ServerResponse>>(`${collection}/${pathParam.id}/reset-password`, { data: body })
        .then((e) => e.data),
    getNetworkInfo: () =>
      http
        .get<BaseResponse<NetworkInfoResponse>>(`${collection}/network-info`)
        .then((e) => e.data)
  })
});

export type ServerRepository = typeof serverRepository;
