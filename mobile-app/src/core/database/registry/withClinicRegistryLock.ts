let tail: Promise<unknown> = Promise.resolve();

/**
 * Serializes clinic-registry read-modify-write operations in this JS runtime.
 */
export function withClinicRegistryLock<T>(
  action: () => Promise<T> | T,
): Promise<T> {
  const run = tail.then(action, action);
  tail = run.then(
    () => undefined,
    () => undefined,
  );
  return run;
}
