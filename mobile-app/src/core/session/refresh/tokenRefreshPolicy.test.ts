import assert from "node:assert/strict";

import { isAccessTokenRefreshDue } from "./tokenRefreshPolicy";

const leadMs = 2 * 60 * 1000;
const now = 1_700_000_000_000;

assert.equal(
  isAccessTokenRefreshDue({
    hasRefreshMaterial: false,
    hasAccessToken: false,
    hasCachedRefreshToken: false,
    expiresAtMs: null,
    now,
    leadMs,
  }),
  false,
);

assert.equal(
  isAccessTokenRefreshDue({
    hasRefreshMaterial: true,
    hasAccessToken: false,
    hasCachedRefreshToken: true,
    expiresAtMs: now + 60 * 60 * 1000,
    now,
    leadMs,
  }),
  true,
);

assert.equal(
  isAccessTokenRefreshDue({
    hasRefreshMaterial: true,
    hasAccessToken: false,
    hasCachedRefreshToken: false,
    expiresAtMs: null,
    now,
    leadMs,
  }),
  false,
);

assert.equal(
  isAccessTokenRefreshDue({
    hasRefreshMaterial: true,
    hasAccessToken: true,
    hasCachedRefreshToken: true,
    expiresAtMs: now + 60 * 60 * 1000,
    now,
    leadMs,
  }),
  false,
);

assert.equal(
  isAccessTokenRefreshDue({
    hasRefreshMaterial: true,
    hasAccessToken: true,
    hasCachedRefreshToken: true,
    expiresAtMs: now + leadMs,
    now,
    leadMs,
  }),
  true,
);

console.log("tokenRefreshPolicy: all assertions passed");
