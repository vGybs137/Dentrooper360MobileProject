import assert from "node:assert/strict";

import { ApiError, AUTH_ERROR_CODES } from "@/core/api";
import { isTerminalRefreshFailure } from "./refreshFailure";

function coded(status: number, code: string): ApiError {
  return new ApiError(code, status, [{ code, message: code }]);
}

assert.equal(isTerminalRefreshFailure(coded(401, AUTH_ERROR_CODES.invalidRefreshToken)), true);
assert.equal(isTerminalRefreshFailure(coded(401, AUTH_ERROR_CODES.sessionRevoked)), true);
// A 401 without a recognised code keeps the stored device credential.
assert.equal(isTerminalRefreshFailure(new ApiError("invalid", 401)), false);
assert.equal(isTerminalRefreshFailure(coded(403, AUTH_ERROR_CODES.deviceLocked)), false);
assert.equal(isTerminalRefreshFailure(new ApiError("timeout", 0)), false);
assert.equal(isTerminalRefreshFailure(new ApiError("unavailable", 500)), false);
assert.equal(isTerminalRefreshFailure(new ApiError("gateway", 502)), false);
assert.equal(isTerminalRefreshFailure(new ApiError("down", 503)), false);
assert.equal(isTerminalRefreshFailure(new Error("boom")), false);
assert.equal(isTerminalRefreshFailure(null), false);

console.log("refreshFailure: all assertions passed");
