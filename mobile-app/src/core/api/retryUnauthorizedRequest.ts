import { isAxiosError, type AxiosInstance, type AxiosResponse } from "axios";

import { apiAuthBinding } from "./apiAuthBinding";
import { apiMessagesBinding } from "./apiMessagesBinding";
import { attachAccessToken } from "./attachAccessToken";
import { toApiError } from "./toApiError";
import { ApiError } from "./types";

function toRejectedError(error: unknown): Promise<never> {
  if (error instanceof ApiError) {
    return Promise.reject(error);
  }

  if (isAxiosError(error)) {
    const status = error.response?.status ?? 0;
    const messages = apiMessagesBinding.get();
    const fallback =
      status === 0
        ? messages.unableToReachServer()
        : error.message || messages.requestFailed();

    return Promise.reject(toApiError(status, error.response?.data, fallback));
  }

  return Promise.reject(error);
}

export async function retryUnauthorizedRequest(
  client: AxiosInstance,
  error: unknown,
): Promise<AxiosResponse> {
  if (!isAxiosError(error)) {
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
