/**
 * Lock when app lock is on and there is no recent unlock, or the idle window
 * has elapsed. Timeout 0 locks on any completed idle interval, including a
 * just-recorded background timestamp.
 */
export function shouldLockSession(
  enabled: boolean,
  lastUnlockedAt: number | null,
  now: number,
  timeoutMs: number,
): boolean {
  if (!enabled) {
    return false;
  }

  if (lastUnlockedAt == null) {
    return true;
  }

  return now - lastUnlockedAt >= timeoutMs;
}
