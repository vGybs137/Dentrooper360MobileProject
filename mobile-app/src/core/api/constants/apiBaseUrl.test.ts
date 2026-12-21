import assert from "node:assert/strict";

import { PRODUCTION_API_URL } from "./apiBaseUrl.constants";
import { isReleaseSafeApiUrl } from "./isReleaseSafeApiUrl";
import { resolveApiBaseUrl } from "./resolveApiBaseUrl";

const release = {
  isDev: false,
  platform: "ios",
  expoHost: null,
} as const;

function releaseUrl(configuredUrl: string | undefined, platform = "ios") {
  return resolveApiBaseUrl({
    ...release,
    platform,
    configuredUrl,
  });
}

function expectReleaseFallback(configuredUrl: string, pattern: RegExp): string {
  const errors: unknown[][] = [];
  const originalError = console.error;
  console.error = (...args: unknown[]) => {
    errors.push(args);
  };

  try {
    assert.equal(releaseUrl(configuredUrl), PRODUCTION_API_URL);
    const logged = errors.map((args) => args.map(String).join(" ")).join("\n");
    assert.match(logged, pattern);
    assert.match(logged, /https:\/\/mobile\.dentrooper\.com/);
    return logged;
  } finally {
    console.error = originalError;
  }
}

assert.equal(isReleaseSafeApiUrl(PRODUCTION_API_URL), true);
assert.equal(releaseUrl(undefined), PRODUCTION_API_URL);
assert.equal(releaseUrl(""), PRODUCTION_API_URL);
assert.equal(releaseUrl("   "), PRODUCTION_API_URL);
assert.equal(
  releaseUrl(undefined, "android"),
  PRODUCTION_API_URL,
);
assert.equal(
  resolveApiBaseUrl({
    isDev: false,
    platform: "android",
    configuredUrl: undefined,
    expoHost: "192.168.1.20",
  }),
  PRODUCTION_API_URL,
);
assert.equal(releaseUrl(PRODUCTION_API_URL, "android"), PRODUCTION_API_URL);
assert.equal(
  releaseUrl("https://staging.example.com"),
  "https://staging.example.com",
);
assert.equal(releaseUrl("https://8.8.8.8"), "https://8.8.8.8");
assert.equal(
  releaseUrl("HTTPS://Mobile.Dentrooper.com"),
  "HTTPS://Mobile.Dentrooper.com",
);

expectReleaseFallback("http://mobile.dentrooper.com", /HTTP/);
expectReleaseFallback("http://localhost:5184", /HTTP/);
expectReleaseFallback("http://192.168.1.20:5184", /HTTP/);
expectReleaseFallback("http://10.0.2.2:5184", /HTTP/);
expectReleaseFallback("https://localhost:5184", /development API host/);
expectReleaseFallback("https://127.0.0.1:5184", /development API host/);
expectReleaseFallback("https://10.0.2.2:5184", /development API host/);
expectReleaseFallback("https://192.168.1.20:5184", /development API host/);
expectReleaseFallback("https://10.1.2.3", /development API host/);
expectReleaseFallback("https://172.16.5.5", /development API host/);
expectReleaseFallback("https://2130706433", /127\.0\.0\.1/);
expectReleaseFallback("https://[::ffff:192.168.1.1]", /development API host/);
expectReleaseFallback("https://foo.ngrok-free.app", /development API host/);
expectReleaseFallback("https://example.ngrok-free.dev", /development API host/);
expectReleaseFallback("https://dev.local", /development API host/);
expectReleaseFallback("https://intranet", /development API host/);
expectReleaseFallback("not a url", /unusable/);

const credentialLog = expectReleaseFallback(
  "https://user:s3cret@mobile.dentrooper.com",
  /embedded credentials/,
);
assert.equal(credentialLog.includes("s3cret"), false);
assert.equal(credentialLog.includes("user:"), false);

assert.equal(isReleaseSafeApiUrl("http://localhost:5184"), false);
assert.equal(isReleaseSafeApiUrl("https://192.168.0.5"), false);

assert.equal(
  resolveApiBaseUrl({
    isDev: true,
    platform: "ios",
    configuredUrl: undefined,
    expoHost: null,
  }),
  "http://localhost:5184",
);
assert.equal(
  resolveApiBaseUrl({
    isDev: true,
    platform: "android",
    configuredUrl: "http://localhost:5184",
    expoHost: null,
  }),
  "http://10.0.2.2:5184",
);
assert.equal(
  resolveApiBaseUrl({
    isDev: true,
    platform: "android",
    configuredUrl: "http://127.0.0.1:5184",
    expoHost: null,
  }),
  "http://10.0.2.2:5184",
);
assert.equal(
  resolveApiBaseUrl({
    isDev: true,
    platform: "ios",
    configuredUrl: undefined,
    expoHost: "192.168.1.8",
  }),
  "http://192.168.1.8:5184",
);

const originalWarn = console.warn;
console.warn = () => {};
try {
  assert.equal(
    resolveApiBaseUrl({
      isDev: true,
      platform: "ios",
      configuredUrl: undefined,
      expoHost: "10.1.1.1",
    }),
    "http://localhost:5184",
  );
} finally {
  console.warn = originalWarn;
}

console.log("apiBaseUrl: all assertions passed");
