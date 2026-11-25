const SECRET_KEYS = new Set([
  "authorization",
  "password",
  "access_token",
  "refresh_token",
  "token",
  "secret",
]);

const BEARER_TOKEN = /Bearer\s+[A-Za-z0-9\-._~+/]+=*/gi;
const JWT = /eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}/g;
const JSON_SECRET =
  /"(password|access_token|refresh_token|authorization|secret|token)"\s*:\s*"[^"]*"/gi;
const FORM_SECRET =
  /\b(password|access_token|refresh_token|authorization|secret|token)=([^&\s]+)/gi;

/** Removes credentials from a log or error string before it leaves the device. */
export function scrubText(value: string): string {
  return value
    .replace(BEARER_TOKEN, "Bearer [redacted]")
    .replace(JWT, "[redacted]")
    .replace(JSON_SECRET, '"$1":"[redacted]"')
    .replace(FORM_SECRET, "$1=[redacted]");
}

export function scrubUnknown(value: unknown): unknown {
  if (typeof value === "string") {
    return scrubText(value);
  }

  if (Array.isArray(value)) {
    return value.map(scrubUnknown);
  }

  if (value && typeof value === "object") {
    return Object.fromEntries(
      Object.entries(value as Record<string, unknown>).map(([key, nested]) => [
        key,
        SECRET_KEYS.has(key.toLowerCase()) ? "[redacted]" : scrubUnknown(nested),
      ]),
    );
  }

  return value;
}

type ScrubbableCrumb = {
  message?: string;
  data?: Record<string, unknown>;
};

type ScrubbableEvent = {
  message?: string;
  extra?: Record<string, unknown> | null;
  request?: {
    headers?: Record<string, unknown>;
    data?: unknown;
    cookies?: unknown;
  };
  exception?: {
    values?: { value?: string }[];
  };
  breadcrumbs?: ScrubbableCrumb[];
};

type ScrubbableLog = {
  message: string;
  attributes?: Record<string, unknown>;
};

export function scrubSentryEvent<T extends ScrubbableEvent>(event: T): T {
  if (typeof event.message === "string") {
    event.message = scrubText(event.message);
  }

  for (const exception of event.exception?.values ?? []) {
    if (typeof exception.value === "string") {
      exception.value = scrubText(exception.value);
    }
  }

  for (const breadcrumb of event.breadcrumbs ?? []) {
    scrubBreadcrumb(breadcrumb);
  }

  if (event.extra) {
    event.extra = scrubUnknown(event.extra) as Record<string, unknown>;
  }

  if (event.request?.headers) {
    event.request.headers = scrubUnknown(event.request.headers) as Record<
      string,
      unknown
    >;
  }

  if (event.request && "data" in event.request) {
    event.request.data = scrubUnknown(event.request.data);
  }

  if (event.request && "cookies" in event.request) {
    event.request.cookies = "[redacted]";
  }

  return event;
}

export function scrubBreadcrumb<T extends ScrubbableCrumb>(breadcrumb: T): T {
  if (typeof breadcrumb.message === "string") {
    breadcrumb.message = scrubText(breadcrumb.message);
  }

  if (breadcrumb.data) {
    breadcrumb.data = scrubUnknown(breadcrumb.data) as Record<string, unknown>;
  }

  return breadcrumb;
}

export function scrubSentryLog<T extends ScrubbableLog>(log: T): T {
  return {
    ...log,
    message: scrubText(log.message),
    attributes: log.attributes
      ? (scrubUnknown(log.attributes) as Record<string, unknown>)
      : log.attributes,
  };
}
