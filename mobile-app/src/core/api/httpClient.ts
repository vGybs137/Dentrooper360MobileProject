import {
  create as createAxiosClient,
  isAxiosError,
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from "axios";

import { API_BASE_URL, API_TIMEOUT_MS } from "./constants/api.constants";
import { attachAccessToken } from "./attachAccessToken";
import { retryUnauthorizedRequest } from "./retryUnauthorizedRequest";
import { unwrapEnvelope } from "./unwrapEnvelope";

const REDACTED_KEYS = new Set([
  "authorization",
  "password",
  "access_token",
  "refresh_token",
  "token",
  "provider_session_token",
  "registration_recovery_token",
  "recovery_token",
  "x-provider-session",
  "api_key",
  "device_api_key",
]);

export const httpClient = createAxiosClient({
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
    data: logBody(config, config.data),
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
    data: logBody(response.config, response.data),
  });
}

function logError(error: unknown): void {
  if (!__DEV__) {
    return;
  }

  if (!isAxiosError(error)) {
    console.log("[api] error", error);
    return;
  }

  console.log("[api] error", {
    method: (error.config?.method ?? "get").toUpperCase(),
    url: error.config ? getRequestUrl(error.config) : undefined,
    code: error.code,
    status: error.response?.status ?? 0,
    message: error.message,
    data: logBody(error.config, error.response?.data),
  });
}

function getRequestUrl(
  config: Pick<InternalAxiosRequestConfig, "baseURL" | "url" | "params">,
): string {
  try {
    return httpClient.getUri(config);
  } catch {
    return `${config.baseURL ?? ""}${config.url ?? ""}`;
  }
}

function hasAuthorizationHeader(config: InternalAxiosRequestConfig): boolean {
  const header = config.headers.Authorization ?? config.headers.authorization;
  return typeof header === "string" && header.length > 0;
}

function countRows(value: unknown): number {
  return Array.isArray(value) ? value.length : 0;
}

function summarizePhotoPayload(
  record: Record<string, unknown>,
  nested: Record<string, unknown> | null,
): { photos: number; hasMore: boolean } | null {
  const photos = Array.isArray(record.photos)
    ? record.photos
    : nested && Array.isArray(nested.photos)
      ? nested.photos
      : null;
  if (!photos) {
    return null;
  }

  return {
    photos: photos.length,
    hasMore: Boolean(nested?.hasMore ?? record.hasMore),
  };
}

function resolveChangesSource(
  record: Record<string, unknown>,
  nested: Record<string, unknown> | null,
): Record<string, unknown> | null {
  if (record.changes && typeof record.changes === "object") {
    return record;
  }
  if (nested?.changes && typeof nested.changes === "object") {
    return nested;
  }
  return null;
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
  const photoSummary = summarizePhotoPayload(record, nested);
  if (photoSummary) {
    return photoSummary;
  }

  const changesSource = resolveChangesSource(record, nested);
  if (!changesSource) {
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

function parseBodyForLog(data: unknown): unknown {
  if (typeof data !== "string") {
    return data;
  }

  try {
    return JSON.parse(data) as unknown;
  } catch {
    return "[serialized-body]";
  }
}

function logBody(
  config: Pick<InternalAxiosRequestConfig, "summarizeLogBody"> | undefined,
  data: unknown,
): unknown {
  const normalized = parseBodyForLog(data);
  if (config?.summarizeLogBody) {
    return summarizeSyncPayload(normalized);
  }

  return redact(normalized);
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
