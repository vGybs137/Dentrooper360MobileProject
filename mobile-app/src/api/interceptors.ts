import axios, {
  type AxiosInstance,
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from "axios";

import { recycleTokens } from "@/helpers/auth/sessionRefresh";
import { t } from "@/i18n";
import { hydrateAuthStore, useAuthStore } from "@/stores";
import { ApiError, type ApiResponse, type ApiResponseError } from "@/types/api";
import { ClinicContextChangedError } from "@/types/errors";

import {
  accessTokenForUnauthorizedRetry,
  canRetryUnauthorizedSession,
  shouldRetryUnauthorizedRequest,
} from "./unauthorizedRetry";

declare module "axios" {
  interface AxiosRequestConfig {
    skipAuth?: boolean;
    _retry?: boolean;
    capturedSessionEpoch?: number;
    capturedCustomerId?: string | null;
    capturedAccessToken?: string | null;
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

function captureRequestSession(config: InternalAxiosRequestConfig): void {
  if (config.capturedSessionEpoch !== undefined) {
    return;
  }

  const state = useAuthStore.getState();
  config.capturedSessionEpoch = state.sessionEpoch;
  config.capturedCustomerId = state.customerId;
  config.capturedAccessToken = state.accessToken;
}

export async function attachAccessToken(
  config: InternalAxiosRequestConfig,
): Promise<InternalAxiosRequestConfig> {
  if (config.skipAuth) {
    return config;
  }

  await hydrateAuthStore();
  captureRequestSession(config);

  if (config._retry) {
    const state = useAuthStore.getState();
    const sessionUnchanged = canRetryUnauthorizedSession({
      capturedSessionEpoch: config.capturedSessionEpoch,
      capturedCustomerId: config.capturedCustomerId,
      liveSessionEpoch: state.sessionEpoch,
      liveCustomerId: state.customerId,
    });
    if (!sessionUnchanged) {
      throw new ClinicContextChangedError();
    }
  }

  const accessToken = useAuthStore.getState().accessToken;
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

  if (!shouldRetryUnauthorizedRequest(config, status) || !config) {
    return Promise.reject(await toRejectedError(error));
  }

  config._retry = true;

  try {
    await recycleTokens();
  } catch (refreshError) {
    // recycleTokens clears the session only when the server returns 401.
    // A timeout or a 5xx rejects here and leaves the refresh token stored.
    return toRejectedError(refreshError);
  }

  try {
    await hydrateAuthStore();
    const state = useAuthStore.getState();
    const sessionUnchanged = canRetryUnauthorizedSession({
      capturedSessionEpoch: config.capturedSessionEpoch,
      capturedCustomerId: config.capturedCustomerId,
      liveSessionEpoch: state.sessionEpoch,
      liveCustomerId: state.customerId,
    });
    if (!sessionUnchanged) {
      return Promise.reject(await toRejectedError(error));
    }

    const retryToken = accessTokenForUnauthorizedRetry({
      capturedAccessToken: config.capturedAccessToken,
      liveAccessToken: state.accessToken,
      sessionUnchanged,
    });
    if (retryToken) {
      config.headers.Authorization = `Bearer ${retryToken}`;
    }
    return await client.request(config);
  } catch (retryError) {
    return toRejectedError(retryError);
  }
}
