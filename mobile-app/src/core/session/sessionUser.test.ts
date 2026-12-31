import assert from "node:assert/strict";

import type { AuthUser } from "@/core/security";
import { userForDeviceSession } from "./sessionUser";

const provider = {
  id: "provider-1",
  operatorId: "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa",
  customerId: "clinic-a",
  fullName: "Ada",
  email: null,
  currencySymbol: null,
  color: null,
  syncScope: null,
  scopeVersion: null,
  roleName: "PROVIDER",
} satisfies AuthUser;

assert.equal(userForDeviceSession(null, provider, false), provider);
assert.equal(userForDeviceSession(null, provider, true), null);
assert.equal(userForDeviceSession(null, null, false), null);

const replacement = { ...provider, id: "provider-2", fullName: "Grace" };
assert.equal(userForDeviceSession(replacement, provider, false), replacement);

console.log("sessionUser: all assertions passed");
