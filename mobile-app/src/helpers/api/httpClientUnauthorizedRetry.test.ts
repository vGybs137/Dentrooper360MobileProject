import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

import { shouldDiscardStaleRefresh } from "@/helpers/auth/sessionLock";

import {
  accessTokenForUnauthorizedRetry,
  shouldRetryUnauthorizedRequest,
} from "./unauthorizedRetry";

const authSource = readFileSync(
  path.resolve(
    path.dirname(fileURLToPath(import.meta.url)),
    "../../api/functions/auth.ts",
  ),
  "utf8",
);

const loginStart = authSource.indexOf("export async function login(");
const loginEnd = authSource.indexOf("export async function refreshSession(");
assert.ok(loginStart >= 0);
assert.ok(loginEnd > loginStart);
const loginSource = authSource.slice(loginStart, loginEnd);

assert.match(loginSource, /AUTH_LOGIN_PATH/);
assert.match(
  loginSource,
  /skipAuth:\s*true/,
  "login HTTP 401 must skip token recycle",
);

assert.equal(
  shouldRetryUnauthorizedRequest({ skipAuth: true }, 401),
  false,
);

assert.equal(shouldDiscardStaleRefresh("clinic-b", "clinic-a"), true);
assert.equal(
  accessTokenForUnauthorizedRetry({
    capturedAccessToken: "token-clinic-a",
    liveAccessToken: "token-clinic-b",
  }),
  "token-clinic-a",
  "401 retry must keep the captured clinic token after a session change",
);

console.log("httpClientUnauthorizedRetry: all assertions passed");
