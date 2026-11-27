import { sameCustomerId } from "@/helpers/auth/customerId";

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

/**
 * A refresh captured its clinic before the request. If a handoff has since
 * committed a different customer id, the refresh must not write or clear.
 */
export function shouldDiscardStaleRefresh(
  committedCustomerId: string | null | undefined,
  capturedCustomerId: string | null | undefined,
): boolean {
  return Boolean(
    committedCustomerId &&
      capturedCustomerId &&
      !sameCustomerId(committedCustomerId, capturedCustomerId),
  );
}
