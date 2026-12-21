import { useIsSwitchingClinic, useTokenRefresh } from "@/core/session";
import { useConnectivitySync, usePeriodicSync } from "@/core/sync";

import { useAppLockOnResume } from "./useAppLockOnResume";

/** App-wide background work: periodic and reconnect sync, token refresh, lock on resume. */
export function useAppLifecycle(): void {
  const isSwitchingClinic = useIsSwitchingClinic();
  usePeriodicSync({ paused: isSwitchingClinic });
  useConnectivitySync({ paused: isSwitchingClinic });
  useTokenRefresh();
  useAppLockOnResume();
}
