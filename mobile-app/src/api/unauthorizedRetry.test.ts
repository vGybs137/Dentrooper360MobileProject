import assert from "node:assert/strict";

import {
  accessTokenForUnauthorizedRetry,
  canRetryUnauthorizedSession,
  shouldRetryUnauthorizedRequest,
} from "./unauthorizedRetry";

assert.equal(shouldRetryUnauthorizedRequest(undefined, 401), false);
assert.equal(shouldRetryUnauthorizedRequest({ skipAuth: true }, 401), false);
assert.equal(shouldRetryUnauthorizedRequest({ _retry: true }, 401), false);
assert.equal(shouldRetryUnauthorizedRequest({}, 500), false);
assert.equal(shouldRetryUnauthorizedRequest({}, 401), true);

assert.equal(
  canRetryUnauthorizedSession({
    capturedSessionEpoch: 1,
    capturedCustomerId: "clinic-a",
    liveSessionEpoch: 1,
    liveCustomerId: "clinic-a",
  }),
  true,
);
assert.equal(
  canRetryUnauthorizedSession({
    capturedSessionEpoch: 1,
    capturedCustomerId: "CLINIC-A",
    liveSessionEpoch: 1,
    liveCustomerId: "clinic-a",
  }),
  true,
);
assert.equal(
  canRetryUnauthorizedSession({
    capturedSessionEpoch: 1,
    capturedCustomerId: "clinic-a",
    liveSessionEpoch: 1,
    liveCustomerId: "clinic-b",
  }),
  false,
);
assert.equal(
  canRetryUnauthorizedSession({
    capturedSessionEpoch: 1,
    capturedCustomerId: "clinic-a",
    liveSessionEpoch: 2,
    liveCustomerId: "clinic-a",
  }),
  false,
);

assert.equal(
  accessTokenForUnauthorizedRetry({
    liveAccessToken: "token-clinic-a-refreshed",
    sessionUnchanged: true,
  }),
  "token-clinic-a-refreshed",
);
assert.equal(
  accessTokenForUnauthorizedRetry({
    capturedAccessToken: "token-clinic-a",
    liveAccessToken: "token-clinic-b",
    sessionUnchanged: false,
  }),
  null,
);

console.log("unauthorizedRetry: all assertions passed");
