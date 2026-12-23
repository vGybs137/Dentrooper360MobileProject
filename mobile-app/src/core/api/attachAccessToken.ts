import type { InternalAxiosRequestConfig } from "axios";

import { apiAuthBinding } from "./apiAuthBinding";

declare module "axios" {
  interface AxiosRequestConfig {
    skipAuth?: boolean;
    _retry?: boolean;
    /** Dev logs show row counts instead of the body for bulk sync payloads. */
    summarizeLogBody?: boolean;
  }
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
