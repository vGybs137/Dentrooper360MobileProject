import assert from "node:assert/strict";

import {
  accessTokenForUnauthorizedRetry,
  shouldRetryUnauthorizedRequest,
} from "./unauthorizedRetry";

assert.equal(shouldRetryUnauthorizedRequest(undefined, 401), false);
assert.equal(shouldRetryUnauthorizedRequest({ skipAuth: true }, 401), false);
assert.equal(shouldRetryUnauthorizedRequest({ _retry: true }, 401), false);
assert.equal(shouldRetryUnauthorizedRequest({}, 500), false);
assert.equal(shouldRetryUnauthorizedRequest({}, 401), true);
assert.equal(shouldRetryUnauthorizedRequest({ skipAuth: false }, 401), true);

assert.equal(
  accessTokenForUnauthorizedRetry({ liveAccessToken: "token-clinic-a" }),
  "token-clinic-a",
);
assert.equal(
  accessTokenForUnauthorizedRetry({ liveAccessToken: null }),
  null,
);
assert.equal(
  accessTokenForUnauthorizedRetry({
    capturedAccessToken: "token-clinic-a",
    liveAccessToken: "token-clinic-b",
  }),
  "token-clinic-b",
);

console.log("httpClientInterceptors: all assertions passed");
