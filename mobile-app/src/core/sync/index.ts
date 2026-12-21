/**
 * Public sync module surface. Prefer importing from `@/core/sync`.
 */

export { SYNC_WIFI_ONLY_MESSAGE } from "./constants/sync.constants";
export { hasUnsyncedChanges } from "./hasUnsyncedChanges";
export { synchronize, type SynchronizeOptions } from "./synchronize";
export { cancelRequestSync, requestSync } from "./requestSync";
export {
  startConnectivitySync,
  stopConnectivitySync,
} from "./services/connectivitySync";
export {
  startPeriodicSync,
  stopPeriodicSync,
} from "./services/periodicSync";
export { isDeviceOnline } from "./isDeviceOnline";
export { isNetInfoOnline } from "./isNetInfoOnline";
export { useConnectivitySync } from "./hooks/useConnectivitySync";
export { useIsOnCellular } from "./hooks/useIsOnCellular";
export { useIsOnline } from "./hooks/useIsOnline";
export { usePeriodicSync } from "./hooks/usePeriodicSync";
export { useStartupSync } from "./hooks/useStartupSync";
export { useSyncStatus } from "./hooks/useSyncStatus";
export {
  canEnterOffline,
  clearSyncStatus,
  hydrateActiveClinicSyncStatus,
  hydrateSyncStatusStore,
  markSyncSucceeded,
  setOfflineMode,
  useCanEnterOffline,
  useIsOfflineMode,
  useLastSuccessfulSyncAt,
  useSyncStatusHasHydrated,
  useSyncStatusStore,
  useSyncWifiOnly,
} from "./state/syncStatusStore";
