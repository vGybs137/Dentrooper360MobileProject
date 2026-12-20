import assert from "node:assert/strict";

import { ApiError } from "@/core/api/types";

import { isTransientSyncError } from "./syncRetry";

assert.equal(isTransientSyncError(new ApiError("offline", 0)), true);
assert.equal(isTransientSyncError(new ApiError("timeout", 408)), true);
assert.equal(isTransientSyncError(new ApiError("rate", 429)), true);
assert.equal(isTransientSyncError(new ApiError("bad gateway", 502)), true);
assert.equal(isTransientSyncError(new ApiError("unavailable", 503)), true);
assert.equal(isTransientSyncError(new ApiError("gateway", 504)), true);
assert.equal(isTransientSyncError(new ApiError("conflict", 409)), false);
assert.equal(isTransientSyncError(new ApiError("unauthorized", 401)), false);
assert.equal(isTransientSyncError(new ApiError("bad request", 400)), false);
assert.equal(isTransientSyncError(new Error("boom")), false);

console.log("syncRetry: all assertions passed");
