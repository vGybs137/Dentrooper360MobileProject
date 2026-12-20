/**
 * Public sync module surface. Prefer importing from `@/core/sync`.
 */

export {
  hasUnsyncedChanges,
  isClinicSyncInFlight,
  synchronize,
  SYNC_WIFI_ONLY_MESSAGE,
  waitForAllClinicSyncsIdle,
  waitForClinicSyncIdle,
  type SynchronizeOptions,
} from "./synchronize";
export { cancelRequestSync, requestSync } from "./requestSync";
export { startConnectivitySync, stopConnectivitySync } from "./services/connectivitySync";
export { startPeriodicSync, stopPeriodicSync } from "./services/periodicSync";
