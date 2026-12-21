import { type Href, useRouter } from "expo-router";
import { type RefObject, useEffect } from "react";

import { clearSession, lockApp } from "@/core/security";
import { grantOfflineAccess, isTerminalRefreshFailure } from "@/core/session";

import { hideNativeSplash } from "./hideNativeSplash";
import { resolveStartupStep } from "./resolveStartupStep";
import { runStartupStep } from "./runStartupStep";
import type { StartupStoreState } from "./useStartupStoreState";

type StartupNavigationInput = {
  store: StartupStoreState;
  pairingReconciled: boolean;
  isRestoring: boolean;
  restoreFailed: boolean;
  offlineEntryReady: boolean;
  restoreAttemptedRef: RefObject<boolean>;
  startRestore: (customerId: string) => void;
  enterSchedule: (offline: boolean) => Promise<void>;
  isValidatingSession: boolean;
  isSessionValid: boolean;
  isSessionInvalid: boolean;
  sessionError: unknown;
  isSyncComplete: boolean;
  isSyncFailed: boolean;
  hasSyncedThisVisit: boolean;
};

/** Re-evaluates the startup state and applies the next transition. */
export function useStartupNavigation(input: StartupNavigationInput): void {
  const { store, pairingReconciled, isRestoring, restoreFailed, offlineEntryReady } = input;
  const { restoreAttemptedRef, startRestore, enterSchedule } = input;
  const { isValidatingSession, isSessionValid, isSessionInvalid, sessionError } = input;
  const { isSyncComplete, isSyncFailed, hasSyncedThisVisit } = input;
  const router = useRouter();

  useEffect(() => {
    const cancellation = { cancelled: false };
    const step = resolveStartupStep(
      {
        ...store,
        pairingReconciled,
        isRestoring,
        restoreFailed,
        offlineEntryReady,
        restoreAttempted: restoreAttemptedRef.current,
        isValidatingSession,
        isSessionValid,
        isSessionInvalid,
        sessionFailureTerminal: isTerminalRefreshFailure(sessionError),
        isSyncComplete,
        isSyncFailed,
        hasSyncedThisVisit,
      },
      grantOfflineAccess,
    );
    runStartupStep(
      step,
      {
        navigate: (href) => router.replace(href as Href),
        hideSplash: hideNativeSplash,
        lockApp,
        enterSchedule,
        startRestore,
        clearSession: () => clearSession(),
      },
      cancellation,
    );
    return () => {
      cancellation.cancelled = true;
    };
  }, [
    store, pairingReconciled, isRestoring, restoreFailed, offlineEntryReady,
    restoreAttemptedRef, startRestore, enterSchedule, isValidatingSession,
    isSessionValid, isSessionInvalid, sessionError, isSyncComplete, isSyncFailed,
    hasSyncedThisVisit, router,
  ]);
}
