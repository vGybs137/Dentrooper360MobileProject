const STARTUP_ONBOARDING_HREF = "/(auth)/onboarding";
const STARTUP_LOGIN_HREF = "/(auth)/login?intro=1";

export type StartupHref = typeof STARTUP_ONBOARDING_HREF | typeof STARTUP_LOGIN_HREF;

export type StartupState = {
  hasHydrated: boolean;
  syncStatusHydrated: boolean;
  pairingReconciled: boolean;
  customerId: string | null;
  isRestoring: boolean;
  restoreFailed: boolean;
  restoreAttempted: boolean;
  offlineEntryReady: boolean;
  isAuthenticated: boolean;
  offlineAccessGranted: boolean;
  canUnlock: boolean;
  canEnterOffline: boolean;
  appLockHydrated: boolean;
  appLockEnabled: boolean;
  isAppLocked: boolean;
  lastUnlockedAt: number | null;
  passwordFallback: boolean;
  isValidatingSession: boolean;
  isSessionValid: boolean;
  isSessionInvalid: boolean;
  sessionFailureTerminal: boolean;
  isSyncComplete: boolean;
  isSyncFailed: boolean;
  hasSyncedThisVisit: boolean;
};

export type StartupStep =
  | { kind: "wait" }
  | { kind: "navigate"; href: StartupHref }
  | { kind: "hideSplash" }
  | { kind: "lock"; isLocked: boolean }
  | { kind: "enterSchedule"; offline: boolean }
  | { kind: "restore"; customerId: string }
  | { kind: "clearSessionThenNavigate"; href: StartupHref };

const WAIT: StartupStep = { kind: "wait" };
const HIDE_SPLASH: StartupStep = { kind: "hideSplash" };

function resolveReadinessStep(state: StartupState): StartupStep | null {
  if (!state.hasHydrated || !state.syncStatusHydrated || !state.pairingReconciled) {
    return WAIT;
  }
  if (!state.customerId) {
    return { kind: "navigate", href: STARTUP_ONBOARDING_HREF };
  }
  if (state.isRestoring) {
    return WAIT;
  }
  if (state.restoreFailed) {
    return HIDE_SPLASH;
  }
  return null;
}

function resolveOfflineEntryStep(
  state: StartupState,
  tryGrantOfflineAccess: () => boolean,
): StartupStep | null {
  if (state.isAuthenticated || !(state.offlineAccessGranted || state.offlineEntryReady)) {
    return null;
  }
  if (!state.appLockHydrated || state.passwordFallback) {
    return WAIT;
  }
  const appLockBlocking =
    state.appLockEnabled &&
    !state.passwordFallback &&
    (state.lastUnlockedAt == null || state.isAppLocked);
  if (appLockBlocking) {
    return { kind: "lock", isLocked: state.isAppLocked };
  }
  if (state.offlineAccessGranted) {
    return { kind: "enterSchedule", offline: true };
  }
  // When the grant is refused, startup continues with the restore and login checks.
  return tryGrantOfflineAccess() ? WAIT : null;
}

function resolveRestoreStep(state: StartupState): StartupStep | null {
  // customerId is always set here; the readiness step already routed unpaired devices.
  if (
    !state.customerId ||
    state.isAuthenticated ||
    !state.canUnlock ||
    state.offlineEntryReady ||
    state.restoreAttempted
  ) {
    return null;
  }
  return state.appLockHydrated ? { kind: "restore", customerId: state.customerId } : WAIT;
}

function resolveSessionStep(state: StartupState): StartupStep | null {
  if (!state.isAuthenticated) {
    return { kind: "navigate", href: STARTUP_LOGIN_HREF };
  }
  if (state.isValidatingSession || state.isRestoring) {
    return WAIT;
  }
  if (state.isSessionInvalid) {
    return state.sessionFailureTerminal
      ? { kind: "clearSessionThenNavigate", href: STARTUP_LOGIN_HREF }
      : HIDE_SPLASH;
  }
  return state.isSessionValid ? null : WAIT;
}

function resolveAppLockStep(state: StartupState): StartupStep | null {
  if (!state.appLockHydrated || state.passwordFallback) {
    return WAIT;
  }
  if (state.appLockEnabled && (state.lastUnlockedAt == null || state.isAppLocked)) {
    return { kind: "lock", isLocked: state.isAppLocked };
  }
  return null;
}

function resolveSyncStep(state: StartupState): StartupStep {
  if (state.isSyncFailed) {
    return state.canEnterOffline ? { kind: "enterSchedule", offline: true } : HIDE_SPLASH;
  }
  if (!state.hasSyncedThisVisit) {
    return WAIT;
  }
  return state.isSyncComplete ? { kind: "enterSchedule", offline: false } : WAIT;
}

/**
 * Decides the next startup transition. The checks run in a fixed order:
 * readiness, offline entry, saved-session restore, session validity, app lock, sync.
 * `tryGrantOfflineAccess` is only called when an offline grant is pending.
 */
export function resolveStartupStep(
  state: StartupState,
  tryGrantOfflineAccess: () => boolean,
): StartupStep {
  return (
    resolveReadinessStep(state) ??
    resolveOfflineEntryStep(state, tryGrantOfflineAccess) ??
    resolveRestoreStep(state) ??
    resolveSessionStep(state) ??
    resolveAppLockStep(state) ??
    resolveSyncStep(state)
  );
}
