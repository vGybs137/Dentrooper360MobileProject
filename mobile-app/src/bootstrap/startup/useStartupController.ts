import { useCallback } from "react";

import { useAppLockStore } from "@/core/security";
import { isTerminalRefreshFailure } from "@/core/session";
import { useStartupSync } from "@/core/sync";

import { useScheduleEntry } from "./useScheduleEntry";
import { useSessionRestore } from "./useSessionRestore";
import { useStartupNavigation } from "./useStartupNavigation";
import { useStartupRecovery } from "./useStartupRecovery";
import { useStartupSessionCheck } from "./useStartupSessionCheck";
import { useStartupStoreState } from "./useStartupStoreState";

/** Runs launch recovery, session restore, startup sync and routing; returns the splash view state. */
export function useStartupController() {
  const store = useStartupStoreState();
  const biometricLoginEnabled = useAppLockStore((state) => state.biometricLoginEnabled);
  const session = useStartupSessionCheck();
  const sync = useStartupSync(session.isSuccess);
  const { enterSchedule, isEntering } = useScheduleEntry(store.customerId);
  const restore = useSessionRestore(biometricLoginEnabled);
  const pairingReconciled = useStartupRecovery(store.hasHydrated, store.syncStatusHydrated);

  useStartupNavigation({
    store,
    pairingReconciled,
    isRestoring: restore.isRestoring,
    restoreFailed: restore.restoreFailed,
    offlineEntryReady: restore.offlineEntryReady,
    restoreAttemptedRef: restore.restoreAttemptedRef,
    startRestore: restore.startRestore,
    enterSchedule,
    isValidatingSession: session.isPending,
    isSessionValid: session.isSuccess,
    isSessionInvalid: session.isError,
    sessionError: session.error,
    isSyncComplete: sync.isSuccess,
    isSyncFailed: sync.isError,
    hasSyncedThisVisit: sync.isFetchedAfterMount,
  });

  const { restoreFailed, retryRestore } = restore;
  const { refetch: retrySessionCheck } = session;
  const { refetch: refetchSync } = sync;
  const retryRestoreOrSession = useCallback(() => {
    if (restoreFailed) {
      retryRestore();
      return;
    }
    void retrySessionCheck();
  }, [restoreFailed, retryRestore, retrySessionCheck]);
  const retrySync = useCallback(() => {
    void refetchSync();
  }, [refetchSync]);
  const continueOffline = useCallback(() => {
    void enterSchedule(true);
  }, [enterSchedule]);

  const showSessionRetry = session.isError && !isTerminalRefreshFailure(session.error);
  const showRestoreRetry = restoreFailed || showSessionRetry;
  return {
    isEntering,
    isRestoringOrChecking: restore.isRestoring || session.isFetching,
    isRetryingSync: sync.isFetching,
    showRestoreRetry,
    showSyncRetry: sync.isError && !store.canEnterOffline && !showRestoreRetry,
    showContinueOffline: sync.isError && store.canEnterOffline && !showRestoreRetry,
    retryRestoreOrSession,
    retrySync,
    continueOffline,
  };
}
