let tail: Promise<unknown> = Promise.resolve();

/**
 * Serializes mutations of the shared pending SQLite file-deletion and
 * key-deletion queues in this JS runtime.
 */
export function withPendingClinicSqliteDeletionLock<T>(
  action: () => Promise<T> | T,
): Promise<T> {
  const run = tail.then(action, action);
  tail = run.then(
    () => undefined,
    () => undefined,
  );
  return run;
}
