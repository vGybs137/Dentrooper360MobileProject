import { useQueryClient } from "@tanstack/react-query";
import { type Href, useRouter } from "expo-router";
import { useCallback, useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";

import { BrandedSplash, Button, ThemedText, ThemedView } from "@/design-system";

import { hideNativeSplash } from "@/helpers/auth/nativeSplash";
import {
  grantOfflineAccess,
  prepareOfflineScheduleEntry,
} from "@/core/session/offlineEntry";
import { isTerminalRefreshFailure } from "@/core/session/refresh/refreshFailure";
import { restoreSavedSession } from "@/core/session/refresh/sessionRefresh";
import { isDeviceOnline } from "@/core/sync/connectivity";
import { loginWithBiometrics, unlockForOfflineEntry } from "@/core/session";
import { clinicDatabaseManager } from "@/core/database/ClinicDatabaseManager";
import { prepareScheduleAppointments } from "@/helpers/schedule/prefetchScheduleAppointments";
import { useStartupSessionCheck } from "@/hooks/auth/useStartupSessionCheck";
import { useStartupSync } from "@/core/sync/hooks/useStartupSync";
import {
  lockApp,
  markAppUnlocked,
  setOfflineMode,
  useAppLockHasHydrated,
  useAppLockStore,
  useCanEnterOffline,
  useCanUnlockSession,
  useCustomerId,
  useAuthStore,
  useHasHydrated,
  useIsAuthenticated,
  useOfflineAccessGranted,
  useSyncStatusHasHydrated,
} from "@/stores";

export default function Index() {
  const { t } = useTranslation("auth");
  const router = useRouter();
  const queryClient = useQueryClient();
  const customerId = useCustomerId();
  const hasHydrated = useHasHydrated();
  const syncStatusHydrated = useSyncStatusHasHydrated();
  const isAuthenticated = useIsAuthenticated();
  const offlineAccessGranted = useOfflineAccessGranted();
  const canUnlock = useCanUnlockSession();
  const canEnterOffline = useCanEnterOffline();
  const appLockHydrated = useAppLockHasHydrated();
  const appLockEnabled = useAppLockStore((state) => state.enabled);
  const isAppLocked = useAppLockStore((state) => state.isLocked);
  const lastUnlockedAt = useAppLockStore((state) => state.lastUnlockedAt);
  const passwordFallback = useAppLockStore((state) => state.passwordFallback);
  const biometricLoginEnabled = useAppLockStore(
    (state) => state.biometricLoginEnabled,
  );
  const isEnteringRef = useRef(false);
  const restoreAttemptedRef = useRef(false);
  const isMountedRef = useRef(true);
  const [isEntering, setIsEntering] = useState(false);
  const [isRestoring, setIsRestoring] = useState(false);
  const [restoreFailed, setRestoreFailed] = useState(false);
  const [offlineEntryReady, setOfflineEntryReady] = useState(false);
  const [pairingReconciled, setPairingReconciled] = useState(false);
  const {
    isPending: isValidatingSession,
    isSuccess: isSessionValid,
    isError: isSessionInvalid,
    error: sessionError,
    refetch: retrySessionCheck,
    isFetching: isCheckingSession,
  } = useStartupSessionCheck();
  const {
    isSuccess: isSyncComplete,
    isError: isSyncFailed,
    isFetchedAfterMount: hasSyncedThisVisit,
    refetch: retrySync,
    isFetching: isRetryingSync,
  } = useStartupSync(isSessionValid);

  const enterSchedule = useCallback(
    async (offline: boolean) => {
      const lock = useAppLockStore.getState();
      if (
        lock.enabled &&
        !lock.passwordFallback &&
        (lock.lastUnlockedAt == null || lock.isLocked)
      ) {
        lockApp();
        return;
      }

      if (isEnteringRef.current) {
        return;
      }

      isEnteringRef.current = true;
      setIsEntering(true);

      try {
        setOfflineMode(offline);
        if (customerId) {
          await clinicDatabaseManager.ensureActive(customerId);
        }
        await prepareScheduleAppointments();
        void hideNativeSplash();
        router.replace("/(tabs)/schedule" as Href);
      } catch {
        isEnteringRef.current = false;
        setIsEntering(false);
      }
    },
    [customerId, router],
  );

  useEffect(() => {
    isMountedRef.current = true;
    return () => {
      isMountedRef.current = false;
    };
  }, []);

  useEffect(() => {
    let cancelled = false;

    if (!hasHydrated || !syncStatusHydrated) {
      return () => {
        cancelled = true;
      };
    }

    setPairingReconciled(false);
    void (async () => {
      const { flushPendingClinicSqliteDeletes } = await import(
        "@/core/database/clinicSqliteFiles"
      );
      await flushPendingClinicSqliteDeletes();

      const {
        FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH,
        clearApplicationData,
      } = await import("@/helpers/sync/clearApplicationData");

      if (FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH) {
        console.warn("[wipe] Clearing all local application data…");
        await clearApplicationData();
        if (!cancelled) {
          setPairingReconciled(true);
          router.replace("/(auth)/onboarding" as Href);
        }
        return;
      }

      const { resumePendingDeviceLogout } = await import(
        "@/core/session/deviceLogout"
      );
      try {
        await resumePendingDeviceLogout();
      } catch {
        // The marker stays set so the next launch deletes any remaining tokens.
      }

      const { resumePendingClinicRemovals } = await import(
        "@/core/session/removeClinic"
      );
      const { reconcilePairedClinicBinding } = await import(
        "@/core/session/reconcilePairedClinicBinding"
      );
      await resumePendingClinicRemovals({ queryClient });
      await reconcilePairedClinicBinding();
      if (!cancelled) {
        setPairingReconciled(true);
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [hasHydrated, queryClient, syncStatusHydrated, router]);

  useEffect(() => {
    let cancelled = false;

    if (!hasHydrated || !syncStatusHydrated || !pairingReconciled) {
      return () => {
        cancelled = true;
      };
    }

    if (!customerId) {
      router.replace("/(auth)/onboarding" as Href);
      return () => {
        cancelled = true;
      };
    }

    if (isRestoring) {
      return () => {
        cancelled = true;
      };
    }

    if (restoreFailed) {
      void hideNativeSplash();
      return () => {
        cancelled = true;
      };
    }

    const appLockBlocking =
      appLockEnabled &&
      !passwordFallback &&
      (lastUnlockedAt == null || isAppLocked);

    if (!isAuthenticated && (offlineAccessGranted || offlineEntryReady)) {
      if (!appLockHydrated || passwordFallback) {
        return () => {
          cancelled = true;
        };
      }

      if (appLockBlocking) {
        if (!isAppLocked) {
          lockApp();
        }
        void hideNativeSplash();
        return () => {
          cancelled = true;
        };
      }

      if (!offlineAccessGranted) {
        if (grantOfflineAccess()) {
          return () => {
            cancelled = true;
          };
        }
      } else {
        void enterSchedule(true);
        return () => {
          cancelled = true;
        };
      }
    }

    if (
      !isAuthenticated &&
      canUnlock &&
      !offlineEntryReady &&
      !restoreAttemptedRef.current
    ) {
      if (!appLockHydrated) {
        return () => {
          cancelled = true;
        };
      }

      restoreAttemptedRef.current = true;
      setIsRestoring(true);
      if (biometricLoginEnabled) {
        void hideNativeSplash();
      }
      void (async () => {
        let deviceOffline = false;
        try {
          deviceOffline = !(await isDeviceOnline());
        } catch {
          deviceOffline = false;
        }

        if (!isMountedRef.current) {
          return;
        }

        if (deviceOffline && (await prepareOfflineScheduleEntry(customerId))) {
          if (!isMountedRef.current) {
            return;
          }
          if (biometricLoginEnabled) {
            const status = await unlockForOfflineEntry();
            if (!isMountedRef.current || status !== "unlocked") {
              return;
            }
          }
          setOfflineEntryReady(true);
          return;
        }

        try {
          if (biometricLoginEnabled) {
            await loginWithBiometrics();
          } else {
            await restoreSavedSession();
          }
        } catch (error: unknown) {
          if (!isMountedRef.current || isTerminalRefreshFailure(error)) {
            return;
          }

          if (await prepareOfflineScheduleEntry(customerId)) {
            if (biometricLoginEnabled) {
              markAppUnlocked();
            }
            setOfflineEntryReady(true);
            return;
          }

          const stillRestorable = useAuthStore.getState().hasRefreshCredential;
          if (stillRestorable) {
            setRestoreFailed(true);
          }
        }
      })().finally(() => {
        if (isMountedRef.current) {
          setIsRestoring(false);
        }
      });
      return () => {
        cancelled = true;
      };
    }

    if (!isAuthenticated) {
      router.replace("/(auth)/login?intro=1" as Href);
      return () => {
        cancelled = true;
      };
    }

    if (isValidatingSession || isRestoring) {
      return () => {
        cancelled = true;
      };
    }

    if (isSessionInvalid) {
      if (isTerminalRefreshFailure(sessionError)) {
        void (async () => {
          const { clearSession } = await import("@/core/security/session/sessionVault");
          await clearSession();
          if (!cancelled) {
            router.replace("/(auth)/login?intro=1" as Href);
          }
        })();
      } else {
        void hideNativeSplash();
      }
      return () => {
        cancelled = true;
      };
    }

    if (!isSessionValid) {
      return () => {
        cancelled = true;
      };
    }

    if (!appLockHydrated || passwordFallback) {
      return () => {
        cancelled = true;
      };
    }

    if (appLockEnabled && (lastUnlockedAt == null || isAppLocked)) {
      if (!isAppLocked) {
        lockApp();
      }
      void hideNativeSplash();
      return () => {
        cancelled = true;
      };
    }

    if (isSyncFailed) {
      if (canEnterOffline) {
        if (!cancelled) {
          void enterSchedule(true);
        }
        return () => {
          cancelled = true;
        };
      }

      void hideNativeSplash();
      return () => {
        cancelled = true;
      };
    }

    if (!hasSyncedThisVisit) {
      return () => {
        cancelled = true;
      };
    }

    if (isSyncComplete) {
      if (!cancelled) {
        void enterSchedule(false);
      }
    }

    return () => {
      cancelled = true;
    };
  }, [
    appLockEnabled,
    appLockHydrated,
    biometricLoginEnabled,
    canEnterOffline,
    canUnlock,
    offlineAccessGranted,
    offlineEntryReady,
    isAppLocked,
    lastUnlockedAt,
    passwordFallback,
    customerId,
    enterSchedule,
    hasHydrated,
    isAuthenticated,
    isSessionInvalid,
    isSessionValid,
    restoreFailed,
    sessionError,
    hasSyncedThisVisit,
    isSyncComplete,
    isSyncFailed,
    isRestoring,
    isValidatingSession,
    pairingReconciled,
    router,
    syncStatusHydrated,
  ]);

  const showSessionRetry =
    isSessionInvalid && !isTerminalRefreshFailure(sessionError);
  const showRestoreRetry = restoreFailed || showSessionRetry;
  const showSyncRetry = isSyncFailed && !canEnterOffline && !showRestoreRetry;
  const showContinueOffline =
    isSyncFailed && canEnterOffline && !showRestoreRetry;
  const retrySyncLabel = isRetryingSync
    ? t("splash.retryingSync")
    : t("splash.retrySync");

  return (
    <BrandedSplash>
      {showRestoreRetry ? (
        <ThemedView align="center" space="compact" variant="stack">
          <ThemedText align="center" tone="muted">
            {t("splash.unableRestore")}
          </ThemedText>
          <Button
            disabled={isRestoring || isCheckingSession || isEntering}
            label={
              isRestoring || isCheckingSession
                ? t("splash.retryingRestore")
                : t("splash.retryRestore")
            }
            onPress={() => {
              if (restoreFailed) {
                restoreAttemptedRef.current = false;
                setRestoreFailed(false);
                return;
              }

              void retrySessionCheck();
            }}
            tone="brand"
          />
        </ThemedView>
      ) : null}
      {showSyncRetry ? (
        <ThemedView align="center" space="compact" variant="stack">
          <ThemedText align="center" tone="muted">
            {t("splash.unableSync")}
          </ThemedText>
          <Button
            disabled={isRetryingSync || isEntering}
            label={retrySyncLabel}
            onPress={() => {
              void retrySync();
            }}
            tone="brand"
          />
        </ThemedView>
      ) : null}
      {showContinueOffline ? (
        <ThemedView align="center" space="compact" variant="stack">
          <ThemedText align="center" tone="muted">
            {t("splash.unableSyncContinue")}
          </ThemedText>
          <Button
            disabled={isEntering}
            label={isEntering ? t("splash.opening") : t("splash.continueOffline")}
            onPress={() => {
              void enterSchedule(true);
            }}
            tone="brand"
          />
          <Button
            disabled={isRetryingSync || isEntering}
            label={retrySyncLabel}
            onPress={() => {
              void retrySync();
            }}
            tone="brand"
            variant="outline"
          />
        </ThemedView>
      ) : null}
    </BrandedSplash>
  );
}
