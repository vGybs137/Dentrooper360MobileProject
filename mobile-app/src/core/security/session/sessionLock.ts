let tail: Promise<unknown> = Promise.resolve();

/**
 * Serializes session writes. The lock is process-local, matching one JS runtime.
 * A refresh holds it only around the commit, not during the network call.
 */
export function withSessionWriteLock<T>(action: () => Promise<T> | T): Promise<T> {
  const run = tail.then(action, action);
  tail = run.then(
    () => undefined,
    () => undefined,
  );
  return run;
}
