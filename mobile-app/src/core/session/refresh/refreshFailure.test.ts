import assert from "node:assert/strict";

import { ApiError } from "@/core/api/types/apiError";
import { isTerminalRefreshFailure } from "./refreshFailure";

assert.equal(isTerminalRefreshFailure(new ApiError("invalid", 401)), true);
assert.equal(isTerminalRefreshFailure(new ApiError("timeout", 0)), false);
assert.equal(isTerminalRefreshFailure(new ApiError("unavailable", 500)), false);
assert.equal(isTerminalRefreshFailure(new ApiError("gateway", 502)), false);
assert.equal(isTerminalRefreshFailure(new ApiError("down", 503)), false);
assert.equal(isTerminalRefreshFailure(new Error("boom")), false);
assert.equal(isTerminalRefreshFailure(null), false);

console.log("refreshFailure: all assertions passed");
