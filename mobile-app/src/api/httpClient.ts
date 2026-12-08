import axios, {
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from "axios";

import { API_BASE_URL, API_TIMEOUT_MS } from "@/constants/api";
import { isReleaseSafeApiUrl } from "@/constants/apiBaseUrl";
import { SYNC_MOBILE_PULL_PATH, SYNC_MOBILE_PUSH_PATH } from "@/constants/sync";
import {
  attachAccessToken,
  retryUnauthorizedRequest,
  unwrapEnvelope,
} from "@/helpers/api/httpClientInterceptors";

if (!__DEV__ && !isReleaseSafeApiUrl(API_BASE_URL)) {
  throw new Error("Release builds require a public HTTPS API base URL.");
}

const REDACTED_KEYS = new Set([
  "authorization",
  "password",
  "access_token",
  "refresh_token",
  "token",
]);

export const httpClient = axios.create({
  baseURL: API_BASE_URL,
  timeout: API_TIMEOUT_MS,
  headers: {
    Accept: "application/json",
    "Content-Type": "application/json",
    ...(API_BASE_URL.includes("ngrok")
      ? { "ngrok-skip-browser-warning": "true" }
      : {}),
  },
});

if (__DEV__) {
  console.log("[api] client ready", {
    baseURL: API_BASE_URL,
    timeoutMs: API_TIMEOUT_MS,
  });
}

httpClient.interceptors.request.use(async (config) => {
  const next = await attachAccessToken(config);
  logRequest(next);
  return next;
});

httpClient.interceptors.response.use(
  (response) => {
    logResponse(response);
    return unwrapEnvelope(response);
  },
  async (error) => {
    logError(error);
    return retryUnauthorizedRequest(httpClient, error);
  },
);

function logRequest(config: InternalAxiosRequestConfig): void {
  if (!__DEV__) {
    return;
  }

  const url = getRequestUrl(config);
  console.log("[api] request", {
    method: (config.method ?? "get").toUpperCase(),
    url,
    skipAuth: Boolean(config.skipAuth),
    hasAuth: hasAuthorizationHeader(config),
    data: logBody(url, config.data),
  });
}

function logResponse(response: AxiosResponse): void {
  if (!__DEV__) {
    return;
  }

  const url = getRequestUrl(response.config);
  console.log("[api] response", {
    method: (response.config.method ?? "get").toUpperCase(),
    url,
    status: response.status,
    data: logBody(url, response.data),
  });
}

function logError(error: unknown): void {
  if (!__DEV__) {
    return;
  }

  if (!axios.isAxiosError(error)) {
    console.log("[api] error", error);
    return;
  }

  console.log("[api] error", {
    method: (error.config?.method ?? "get").toUpperCase(),
    url: error.config ? getRequestUrl(error.config) : undefined,
    code: error.code,
    status: error.response?.status ?? 0,
    message: error.message,
    data: error.config
      ? logBody(getRequestUrl(error.config), error.response?.data)
      : redact(error.response?.data),
  });
}

function getRequestUrl(
  config: Pick<InternalAxiosRequestConfig, "baseURL" | "url" | "params">,
): string {
  try {
    return axios.getUri(config);
  } catch {
    return `${config.baseURL ?? ""}${config.url ?? ""}`;
  }
}

function hasAuthorizationHeader(config: InternalAxiosRequestConfig): boolean {
  const header = config.headers.Authorization ?? config.headers.authorization;
  return typeof header === "string" && header.length > 0;
}

function isSyncRequestUrl(url: string): boolean {
  return (
    url.includes(SYNC_MOBILE_PULL_PATH) || url.includes(SYNC_MOBILE_PUSH_PATH)
  );
}

function countRows(value: unknown): number {
  return Array.isArray(value) ? value.length : 0;
}

/** Counts only. A full pull body of thousands of rows must not hit the dev log. */
function summarizeSyncPayload(data: unknown): unknown {
  if (!data || typeof data !== "object") {
    return data;
  }

  const record = data as Record<string, unknown>;
  const nested =
    record.data && typeof record.data === "object"
      ? (record.data as Record<string, unknown>)
      : null;
  const changesSource =
    record.changes && typeof record.changes === "object"
      ? record
      : nested?.changes && typeof nested.changes === "object"
        ? nested
        : null;

  if (!changesSource || !changesSource.changes) {
    return { keys: Object.keys(record) };
  }

  const counts: Record<
    string,
    { created: number; updated: number; deleted: number }
  > = {};

  for (const [table, value] of Object.entries(
    changesSource.changes as Record<string, unknown>,
  )) {
    if (!value || typeof value !== "object") {
      continue;
    }

    const bucket = value as Record<string, unknown>;
    counts[table] = {
      created: countRows(bucket.created),
      updated: countRows(bucket.updated),
      deleted: countRows(bucket.deleted),
    };
  }

  return {
    timestamp: changesSource.timestamp ?? record.timestamp,
    changes: counts,
  };
}

function logBody(url: string, data: unknown): unknown {
  if (isSyncRequestUrl(url)) {
    return summarizeSyncPayload(data);
  }

  return redact(data);
}

function redact(value: unknown): unknown {
  if (Array.isArray(value)) {
    return value.map(redact);
  }

  if (value && typeof value === "object") {
    return Object.fromEntries(
      Object.entries(value as Record<string, unknown>).map(([key, nested]) => [
        key,
        REDACTED_KEYS.has(key.toLowerCase()) ? "[redacted]" : redact(nested),
      ]),
    );
  }

  return value;
}
