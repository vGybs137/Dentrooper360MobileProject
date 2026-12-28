import type { InternalAxiosRequestConfig } from "axios";

import { apiAuthBinding } from "./apiAuthBinding";
import { PROVIDER_SESSION_HEADER } from "./constants/providerSessionHeader.constants";

declare module "axios" {
  interface AxiosRequestConfig {
    skipAuth?: boolean;
    /** Clinical requests that also send the provider session header. */
    withProviderSession?: boolean;
    _retry?: boolean;
    /** Credential scope captured when the request was sent. */
    _authScope?: string;
    _sentAccessToken?: string | null;
    _sentProviderSession?: boolean;
    /** Dev logs show row counts instead of the body for bulk sync payloads. */
    summarizeLogBody?: boolean;
  }
}

/** Sets the device bearer token and, for opted-in requests, the provider session header. */
export async function attachAccessToken(
  config: InternalAxiosRequestConfig,
): Promise<InternalAxiosRequestConfig> {
  if (config.skipAuth) {
    return config;
  }

  const credentials = await apiAuthBinding.require().getRequestCredentials();
  config._authScope = credentials.scopeKey;
  config._sentAccessToken = credentials.accessToken;
  if (credentials.accessToken) {
    config.headers.Authorization = `Bearer ${credentials.accessToken}`;
  } else {
    delete config.headers.Authorization;
  }

  const sendProvider = Boolean(
    config.withProviderSession && credentials.providerSessionToken,
  );
  config._sentProviderSession = sendProvider;
  if (sendProvider) {
    config.headers[PROVIDER_SESSION_HEADER] = credentials.providerSessionToken;
  } else {
    delete config.headers[PROVIDER_SESSION_HEADER];
  }

  return config;
}
