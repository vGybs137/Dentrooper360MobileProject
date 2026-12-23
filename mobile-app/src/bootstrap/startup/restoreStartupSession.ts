import { markAppUnlocked, useAuthStore } from "@/core/security";
import {
  isTerminalRefreshFailure,
  loginWithBiometrics,
  prepareOfflineScheduleEntry,
  restoreSavedSession,
  unlockForOfflineEntry,
} from "@/core/session";
import { isDeviceOnline } from "@/core/sync";

type RestoreStartupSessionOptions = {
  customerId: string;
  biometricLoginEnabled: boolean;
  isMounted: () => boolean;
  onOfflineEntryReady: () => void;
  onRestoreFailed: () => void;
};

async function isDeviceOffline(): Promise<boolean> {
  try {
    return !(await isDeviceOnline());
  } catch {
    return false;
  }
}

async function unlockOfflineEntry(options: RestoreStartupSessionOptions): Promise<void> {
  if (!options.isMounted()) {
    return;
  }
  if (options.biometricLoginEnabled) {
    const status = await unlockForOfflineEntry();
    if (!options.isMounted() || status !== "unlocked") {
      return;
    }
  }
  options.onOfflineEntryReady();
}

async function recoverFromRestoreFailure(
  error: unknown,
  options: RestoreStartupSessionOptions,
): Promise<void> {
  if (!options.isMounted() || isTerminalRefreshFailure(error)) {
    return;
  }

  if (await prepareOfflineScheduleEntry(options.customerId)) {
    if (options.biometricLoginEnabled) {
      markAppUnlocked();
    }
    options.onOfflineEntryReady();
    return;
  }

  const stillRestorable = useAuthStore.getState().hasRefreshCredential;
  if (stillRestorable) {
    options.onRestoreFailed();
  }
}

/**
 * Restores the saved session at launch. Offline devices with a synced clinic
 * enter offline; otherwise the refresh token (or biometric login) is used.
 */
export async function restoreStartupSession(
  options: RestoreStartupSessionOptions,
): Promise<void> {
  const deviceOffline = await isDeviceOffline();
  if (!options.isMounted()) {
    return;
  }

  if (deviceOffline && (await prepareOfflineScheduleEntry(options.customerId))) {
    await unlockOfflineEntry(options);
    return;
  }

  try {
    if (options.biometricLoginEnabled) {
      await loginWithBiometrics();
    } else {
      await restoreSavedSession();
    }
  } catch (error: unknown) {
    await recoverFromRestoreFailure(error, options);
  }
}
