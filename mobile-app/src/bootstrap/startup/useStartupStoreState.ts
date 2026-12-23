import { useMemo } from "react";

import {
  useAppLockHasHydrated,
  useAppLockStore,
  useCanUnlockSession,
  useCustomerId,
  useHasHydrated,
  useIsAuthenticated,
  useOfflineAccessGranted,
} from "@/core/security";
import { useCanEnterOffline, useSyncStatusHasHydrated } from "@/core/sync";

import type { StartupState } from "./resolveStartupStep";

export type StartupStoreState = Pick<
  StartupState,
  | "hasHydrated"
  | "syncStatusHydrated"
  | "customerId"
  | "isAuthenticated"
  | "offlineAccessGranted"
  | "canUnlock"
  | "canEnterOffline"
  | "appLockHydrated"
  | "appLockEnabled"
  | "isAppLocked"
  | "lastUnlockedAt"
  | "passwordFallback"
>;

/** Persisted session, sync and app-lock values that drive startup. Stable while unchanged. */
export function useStartupStoreState(): StartupStoreState {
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

  return useMemo(
    () => ({
      hasHydrated,
      syncStatusHydrated,
      customerId,
      isAuthenticated,
      offlineAccessGranted,
      canUnlock,
      canEnterOffline,
      appLockHydrated,
      appLockEnabled,
      isAppLocked,
      lastUnlockedAt,
      passwordFallback,
    }),
    [
      hasHydrated,
      syncStatusHydrated,
      customerId,
      isAuthenticated,
      offlineAccessGranted,
      canUnlock,
      canEnterOffline,
      appLockHydrated,
      appLockEnabled,
      isAppLocked,
      lastUnlockedAt,
      passwordFallback,
    ],
  );
}
