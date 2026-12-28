import { isAxiosError, type AxiosInstance, type AxiosResponse } from "axios";

import { apiAuthBinding } from "./apiAuthBinding";
import { apiMessagesBinding } from "./apiMessagesBinding";
import { attachAccessToken } from "./attachAccessToken";
import { classifyAuthFailure } from "./classifyAuthFailure";
import { toApiError } from "./toApiError";
import { ApiError } from "./types";

function toClientError(error: unknown): unknown {
  if (error instanceof ApiError || !isAxiosError(error)) {
    return error;
  }

  const status = error.response?.status ?? 0;
  const messages = apiMessagesBinding.get();
  const fallback =
    status === 0
      ? messages.unableToReachServer()
      : error.message || messages.requestFailed();

  return toApiError(status, error.response?.data, fallback);
}

/**
 * Applies the recovery allowed by the backend error code. A request is retried
 * at most once, only after a device refresh, and only while the registration,
 * provider session and session generation it was sent with are still current.
 */
export async function retryUnauthorizedRequest(
  client: AxiosInstance,
  error: unknown,
): Promise<AxiosResponse> {
  const clientError = toClientError(error);
  const config = isAxiosError(error) ? error.config : undefined;
  if (!config || config.skipAuth || !(clientError instanceof ApiError)) {
    return Promise.reject(clientError);
  }

  const port = apiAuthBinding.require();
  const scopeKey = config._authScope ?? "";
  const action = classifyAuthFailure({
    status: clientError.status,
    codes: clientError.errors.map((entry) => entry.code),
    sentAccessToken: Boolean(config._sentAccessToken),
    sentProviderSession: Boolean(config._sentProviderSession),
  });

  if (action === "reject_provider_session") {
    await port.rejectProviderSession(scopeKey, clientError.errors[0]?.code ?? "");
    return Promise.reject(clientError);
  }

  if (action !== "refresh_device_session" || config._retry) {
    return Promise.reject(clientError);
  }

  config._retry = true;
  try {
    if (!(await port.refreshForScope(scopeKey, config._sentAccessToken ?? null))) {
      return Promise.reject(clientError);
    }
    const next = await attachAccessToken(config);
    if (next._authScope !== scopeKey) {
      return Promise.reject(clientError);
    }
    return await client.request(next);
  } catch (retryError) {
    return Promise.reject(toClientError(retryError));
  }
}
