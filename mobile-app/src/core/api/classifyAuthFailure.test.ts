import assert from "node:assert/strict";

import { classifyAuthFailure } from "./classifyAuthFailure";
import { AUTH_ERROR_CODES } from "./constants/authErrorCodes.constants";

function classify(
  status: number,
  codes: string[],
  sent: { access?: boolean; provider?: boolean } = {},
) {
  return classifyAuthFailure({
    status,
    codes,
    sentAccessToken: sent.access ?? true,
    sentProviderSession: sent.provider ?? true,
  });
}

assert.equal(classify(401, [AUTH_ERROR_CODES.accessTokenExpired]), "refresh_device_session");
assert.equal(classify(401, [AUTH_ERROR_CODES.sessionExpired]), "refresh_device_session");
assert.equal(
  classify(401, [AUTH_ERROR_CODES.authenticationRequired], { access: false }),
  "refresh_device_session",
);

// A 401 is never retried blindly.
assert.equal(classify(401, []), "none");
assert.equal(classify(401, [AUTH_ERROR_CODES.invalidAccessToken]), "none");
assert.equal(classify(401, [AUTH_ERROR_CODES.sessionRevoked]), "none");
assert.equal(classify(401, [AUTH_ERROR_CODES.deviceNotPaired]), "none");
assert.equal(classify(401, [AUTH_ERROR_CODES.authenticationRequired]), "none");
assert.equal(classify(403, [AUTH_ERROR_CODES.deviceLocked]), "none");
assert.equal(classify(403, [AUTH_ERROR_CODES.accessTokenExpired]), "none");

for (const code of [
  AUTH_ERROR_CODES.providerSessionExpired,
  AUTH_ERROR_CODES.providerSessionRevoked,
  AUTH_ERROR_CODES.providerSessionInvalid,
  AUTH_ERROR_CODES.providerSessionMismatch,
  AUTH_ERROR_CODES.providerDeactivated,
]) {
  assert.equal(classify(401, [code]), "reject_provider_session");
  assert.equal(classify(403, [code]), "reject_provider_session");
  // A provider code for a request that carried no provider token cannot sign anyone out.
  assert.equal(classify(401, [code], { provider: false }), "none");
}

assert.equal(classify(401, [AUTH_ERROR_CODES.providerSessionRequired]), "none");
assert.equal(classify(0, []), "none");
assert.equal(classify(500, [AUTH_ERROR_CODES.accessTokenExpired]), "none");

console.log("classifyAuthFailure: all assertions passed");
