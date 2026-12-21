import {
  APP_LOCK_TIMEOUTS,
  type AppLockTimeoutMs,
} from "./appLockTimeouts.constants";

export function isAppLockTimeoutMs(value: number): value is AppLockTimeoutMs {
  return (APP_LOCK_TIMEOUTS as readonly number[]).includes(value);
}
