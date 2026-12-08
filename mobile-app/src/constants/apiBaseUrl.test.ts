import assert from "node:assert/strict";

import {
  PRODUCTION_API_URL,
  ReleaseApiUrlError,
  isReleaseSafeApiUrl,
  resolveApiBaseUrl,
} from "./apiBaseUrl";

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

function expectReleaseRefusal(configuredUrl: string, pattern: RegExp) {
  assert.throws(
    () => releaseUrl(configuredUrl),
    (error: unknown) => {
      assert.ok(error instanceof ReleaseApiUrlError);
      assert.match(error.message, pattern);
      return true;
    },
  );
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

expectReleaseRefusal("http://mobile.dentrooper.com", /HTTP/);
expectReleaseRefusal("http://localhost:5184", /HTTP/);
expectReleaseRefusal("http://192.168.1.20:5184", /HTTP/);
expectReleaseRefusal("http://10.0.2.2:5184", /HTTP/);
expectReleaseRefusal("https://localhost:5184", /development API host/);
expectReleaseRefusal("https://127.0.0.1:5184", /development API host/);
expectReleaseRefusal("https://10.0.2.2:5184", /development API host/);
expectReleaseRefusal("https://192.168.1.20:5184", /development API host/);
expectReleaseRefusal("https://10.1.2.3", /development API host/);
expectReleaseRefusal("https://172.16.5.5", /development API host/);
expectReleaseRefusal("https://2130706433", /127\.0\.0\.1/);
expectReleaseRefusal("https://[::ffff:192.168.1.1]", /development API host/);
expectReleaseRefusal("https://foo.ngrok-free.app", /development API host/);
expectReleaseRefusal("https://dev.local", /development API host/);
expectReleaseRefusal("https://intranet", /development API host/);
expectReleaseRefusal("not a url", /unusable/);

assert.throws(
  () => releaseUrl("https://user:s3cret@mobile.dentrooper.com"),
  (error: unknown) => {
    assert.ok(error instanceof ReleaseApiUrlError);
    assert.match(error.message, /embedded credentials/);
    assert.equal(error.message.includes("s3cret"), false);
    assert.equal(error.message.includes("user:"), false);
    return true;
  },
);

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
