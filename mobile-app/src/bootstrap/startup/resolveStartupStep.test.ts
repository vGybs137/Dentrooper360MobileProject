import assert from "node:assert/strict";

import { resolveStartupStep, type StartupState } from "./resolveStartupStep";

const clinic = "01a08792-e890-750c-be6d-a93b2abf43db";

const ready: StartupState = {
  hasHydrated: true,
  syncStatusHydrated: true,
  pairingReconciled: true,
  customerId: clinic,
  isRestoring: false,
  restoreFailed: false,
  restoreAttempted: false,
  offlineEntryReady: false,
  isAuthenticated: true,
  offlineAccessGranted: false,
  canUnlock: true,
  canEnterOffline: false,
  appLockHydrated: true,
  appLockEnabled: false,
  isAppLocked: false,
  lastUnlockedAt: null,
  passwordFallback: false,
  isValidatingSession: false,
  isSessionValid: true,
  isSessionInvalid: false,
  sessionFailureTerminal: false,
  isSyncComplete: true,
  isSyncFailed: false,
  hasSyncedThisVisit: true,
};

const neverGrant = () => {
  throw new Error("offline grant must not be requested");
};

function step(overrides: Partial<StartupState>, grant: () => boolean = neverGrant) {
  return resolveStartupStep({ ...ready, ...overrides }, grant);
}

// Readiness gates run first.
assert.deepEqual(step({ hasHydrated: false, customerId: null }), { kind: "wait" });
assert.deepEqual(step({ syncStatusHydrated: false }), { kind: "wait" });
assert.deepEqual(step({ pairingReconciled: false, customerId: null }), { kind: "wait" });
assert.deepEqual(step({ customerId: null, isRestoring: true }), {
  kind: "navigate",
  href: "/(auth)/onboarding",
});
assert.deepEqual(step({ isRestoring: true, restoreFailed: true }), { kind: "wait" });
assert.deepEqual(step({ restoreFailed: true, isAuthenticated: false }), { kind: "hideSplash" });

// Offline entry for an unauthenticated device.
const offline: Partial<StartupState> = { isAuthenticated: false, offlineAccessGranted: true };
assert.deepEqual(step({ ...offline, appLockHydrated: false }), { kind: "wait" });
assert.deepEqual(step({ ...offline, passwordFallback: true }), { kind: "wait" });
assert.deepEqual(step({ ...offline, appLockEnabled: true, lastUnlockedAt: null }), {
  kind: "lock",
  isLocked: false,
});
assert.deepEqual(step({ ...offline, appLockEnabled: true, lastUnlockedAt: 1, isAppLocked: true }), {
  kind: "lock",
  isLocked: true,
});
assert.deepEqual(step({ ...offline, appLockEnabled: true, lastUnlockedAt: 1 }), {
  kind: "enterSchedule",
  offline: true,
});

// A pending grant is requested once; when granted startup waits for the store update.
let grants = 0;
assert.deepEqual(
  step({ isAuthenticated: false, offlineEntryReady: true }, () => {
    grants += 1;
    return true;
  }),
  { kind: "wait" },
);
assert.equal(grants, 1);

// When the grant is refused, the restore and login checks still run.
assert.deepEqual(
  step({ isAuthenticated: false, offlineEntryReady: true, canUnlock: false }, () => false),
  { kind: "navigate", href: "/(auth)/login?intro=1" },
);

// Saved-session restore runs once, after app-lock hydration.
const restorable: Partial<StartupState> = { isAuthenticated: false, canUnlock: true };
assert.deepEqual(step({ ...restorable, appLockHydrated: false }), { kind: "wait" });
assert.deepEqual(step(restorable), { kind: "restore", customerId: clinic });
assert.deepEqual(step({ ...restorable, restoreAttempted: true }), {
  kind: "navigate",
  href: "/(auth)/login?intro=1",
});
assert.deepEqual(step({ isAuthenticated: false, canUnlock: false }), {
  kind: "navigate",
  href: "/(auth)/login?intro=1",
});

// Session validation.
assert.deepEqual(step({ isValidatingSession: true, isSessionValid: false }), { kind: "wait" });
assert.deepEqual(step({ isSessionValid: false, isSessionInvalid: true }), { kind: "hideSplash" });
assert.deepEqual(
  step({ isSessionValid: false, isSessionInvalid: true, sessionFailureTerminal: true }),
  { kind: "clearSessionThenNavigate", href: "/(auth)/login?intro=1" },
);
assert.deepEqual(step({ isSessionValid: false }), { kind: "wait" });

// App lock after a valid session.
assert.deepEqual(step({ appLockHydrated: false }), { kind: "wait" });
assert.deepEqual(step({ passwordFallback: true }), { kind: "wait" });
assert.deepEqual(step({ appLockEnabled: true, lastUnlockedAt: null }), {
  kind: "lock",
  isLocked: false,
});
assert.deepEqual(step({ appLockEnabled: true, lastUnlockedAt: 1 }), {
  kind: "enterSchedule",
  offline: false,
});

// Startup sync.
assert.deepEqual(step({ isSyncFailed: true, canEnterOffline: true }), {
  kind: "enterSchedule",
  offline: true,
});
assert.deepEqual(step({ isSyncFailed: true }), { kind: "hideSplash" });
assert.deepEqual(step({ hasSyncedThisVisit: false }), { kind: "wait" });
assert.deepEqual(step({ isSyncComplete: false }), { kind: "wait" });
assert.deepEqual(step({}), { kind: "enterSchedule", offline: false });

console.log("resolveStartupStep: ok");
