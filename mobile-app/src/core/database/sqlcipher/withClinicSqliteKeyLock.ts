let tail: Promise<unknown> = Promise.resolve();

/** Serializes clinic SQLCipher key create, index and delete operations. */
export function withClinicSqliteKeyLock<T>(
  action: () => Promise<T> | T,
): Promise<T> {
  const run = tail.then(action, action);
  tail = run.then(
    () => undefined,
    () => undefined,
  );
  return run;
}
