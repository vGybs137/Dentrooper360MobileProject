import { useTokenRefresh } from "@/core/session";
import { useConnectivitySync, usePeriodicSync } from "@/core/sync";

import { useAppLockOnResume } from "./useAppLockOnResume";

/** App-wide background work: periodic and reconnect sync, token refresh, lock on resume. */
export function useAppLifecycle(): void {
  usePeriodicSync();
  useConnectivitySync();
  useTokenRefresh();
  useAppLockOnResume();
}
