import axios, {
  type AxiosInstance,
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from "axios";

import { apiAuthBinding } from "@/core/api/apiAuthBinding";
import { t } from "@/localization/i18n";
import { ApiError, type ApiResponse, type ApiResponseError } from "@/core/api/types";

declare module "axios" {
  interface AxiosRequestConfig {
    skipAuth?: boolean;
    _retry?: boolean;
    /** Dev logs show row counts instead of the body for bulk sync payloads. */
    summarizeLogBody?: boolean;
  }
}

function isApiResponse(value: unknown): value is ApiResponse<unknown> {
  return typeof value === "object" && value !== null && "success" in value;
}

function toApiError(
  status: number,
  payload: unknown,
  fallback: string,
): ApiError {
  if (isApiResponse(payload) && payload.errors?.length) {
    const errors: ApiResponseError[] = payload.errors;
    return new ApiError(errors[0]?.message ?? fallback, status, errors);
  }

  return new ApiError(fallback, status);
}

export async function attachAccessToken(
  config: InternalAxiosRequestConfig,
): Promise<InternalAxiosRequestConfig> {
  if (config.skipAuth) {
    return config;
  }

  const accessToken = await apiAuthBinding.require().getAccessToken();
  if (accessToken) {
    config.headers.Authorization = `Bearer ${accessToken}`;
  }

  return config;
}

export function unwrapEnvelope(response: AxiosResponse): AxiosResponse {
  if (response.status === 204 || response.data == null || response.data === "") {
    return response;
  }

  const payload = response.data;

  if (!isApiResponse(payload)) {
    return response;
  }

  if (!payload.success) {
    throw toApiError(response.status, payload, t("sync:network.requestFailed"));
  }

  response.data = payload.data;
  return response;
}

export function toRejectedError(error: unknown): Promise<never> {
  if (error instanceof ApiError) {
    return Promise.reject(error);
  }

  if (axios.isAxiosError(error)) {
    const status = error.response?.status ?? 0;
    const fallback =
      status === 0
        ? t("sync:network.unableReach")
        : error.message || t("sync:network.requestFailed");

    return Promise.reject(toApiError(status, error.response?.data, fallback));
  }

  return Promise.reject(error);
}

export async function retryUnauthorizedRequest(
  client: AxiosInstance,
  error: unknown,
): Promise<AxiosResponse> {
  if (!axios.isAxiosError(error)) {
    return Promise.reject(await toRejectedError(error));
  }

  const config = error.config;
  const status = error.response?.status ?? 0;

  if (
    !config ||
    config.skipAuth ||
    config._retry ||
    status !== 401
  ) {
    return Promise.reject(await toRejectedError(error));
  }

  config._retry = true;

  try {
    await apiAuthBinding.require().refreshTokens();
  } catch (refreshError) {
    // The bound refresh clears the session only when the server returns 401.
    // A timeout or a 5xx rejects here and leaves the refresh token stored.
    return toRejectedError(refreshError);
  }

  try {
    const next = await attachAccessToken(config);
    return await client.request(next);
  } catch (retryError) {
    return toRejectedError(retryError);
  }
}
