export type SessionMessagesPort = {
  sessionRefreshFailed: () => string;
  biometricPrompt: () => string;
  biometricEnablePrompt: () => string;
  clinicSyncBeforeSwitch: () => string;
  clinicStillPending: () => string;
  clinicColdNeedsOnline: () => string;
  clinicSwitchFailed: () => string;
  clinicSessionRequired: () => string;
  clinicNoActive: () => string;
  clinicSwitchDisabled: () => string;
};

const fallbackMessages: SessionMessagesPort = {
  sessionRefreshFailed: () => "Session could not be refreshed.",
  biometricPrompt: () => "Authenticate to continue",
  biometricEnablePrompt: () => "Enable biometric sign-in",
  clinicSyncBeforeSwitch: () => "Sync pending changes before switching clinics.",
  clinicStillPending: () => "Pending changes still remain on this clinic.",
  clinicColdNeedsOnline: () => "Go online to open this clinic.",
  clinicSwitchFailed: () => "Unable to switch clinics.",
  clinicSessionRequired: () => "Sign in again to switch clinics.",
  clinicNoActive: () => "No active clinic session.",
  clinicSwitchDisabled: () => "Clinic switching is disabled.",
};

let bound: SessionMessagesPort = fallbackMessages;

/**
 * Narrow user-facing message contract for core/session workflows. Bootstrap
 * binds localized getters during application initialization.
 */
export const sessionMessagesBinding = {
  bind(port: SessionMessagesPort): void {
    bound = port;
  },
  get(): SessionMessagesPort {
    return bound;
  },
};
