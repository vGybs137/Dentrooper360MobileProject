const blocked = new Set<string>();
const removal = new Set<string>();
const inFlight = new Map<string, number>();
const waiters = new Map<string, (() => void)[]>();

function currentCount(storeKey: string): number {
  return inFlight.get(storeKey) ?? 0;
}

function notifyWaiters(storeKey: string): void {
  if (currentCount(storeKey) > 0) {
    return;
  }
  const pending = waiters.get(storeKey) ?? [];
  waiters.delete(storeKey);
  for (const resolve of pending) {
    resolve();
  }
}

/** Refuses new clinical writes for one operator store. */
export function blockClinicDatabaseWrites(storeKey: string): void {
  if (!storeKey) {
    throw new Error("A clinic database write gate requires a store key.");
  }
  blocked.add(storeKey);
}

/** Allows clinical writes after the store is opened again. */
export function unblockClinicDatabaseWrites(storeKey: string): void {
  if (removal.has(storeKey)) {
    return;
  }
  blocked.delete(storeKey);
}

/** Seals writes for the whole inspect-and-delete sequence, including inspect-open. */
export function beginClinicDatabaseRemoval(storeKey: string): void {
  if (!storeKey) {
    throw new Error("A clinic database removal requires a store key.");
  }
  removal.add(storeKey);
  blocked.add(storeKey);
}

/** Ends a removal seal. Live reopen unblocks writes. */
export function endClinicDatabaseRemoval(
  storeKey: string,
  options?: { readonly unblock?: boolean },
): void {
  removal.delete(storeKey);
  if (options?.unblock) {
    blocked.delete(storeKey);
  }
}

export function isClinicDatabaseRemovalInProgress(storeKey: string): boolean {
  return removal.has(storeKey);
}

export function isClinicDatabaseWriteBlocked(storeKey: string): boolean {
  return blocked.has(storeKey);
}

/** Registers one in-flight write or fails closed if the store is sealed. */
export function enterClinicDatabaseWrite(storeKey: string): void {
  if (!storeKey) {
    throw new Error("A clinic database write requires a store key.");
  }
  if (blocked.has(storeKey)) {
    throw new Error(
      "Clinic database writes are suspended while this store is being inspected or removed.",
    );
  }
  inFlight.set(storeKey, currentCount(storeKey) + 1);
}

export function leaveClinicDatabaseWrite(storeKey: string): void {
  const next = Math.max(0, currentCount(storeKey) - 1);
  if (next === 0) {
    inFlight.delete(storeKey);
  } else {
    inFlight.set(storeKey, next);
  }
  notifyWaiters(storeKey);
}

/** Waits until previously obtained handles finish their in-flight writes. */
export function waitForClinicDatabaseWrites(storeKey: string): Promise<void> {
  if (currentCount(storeKey) === 0) {
    return Promise.resolve();
  }
  return new Promise((resolve) => {
    const pending = waiters.get(storeKey) ?? [];
    pending.push(resolve);
    waiters.set(storeKey, pending);
  });
}
