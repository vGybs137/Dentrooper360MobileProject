import {
  blockClinicDatabaseWrites,
  waitForClinicDatabaseWrites,
} from "./clinicDatabaseWriteGate";
import { closeClinicDatabase } from "./closeClinicDatabase";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import { sameOperatorScope } from "./sameOperatorScope";
import {
  withOperatorClinicLifecycleLock,
  type OperatorClinicLifecycleLease,
} from "./withOperatorClinicLifecycleLock";

type CloseManagedHandleContext = {
  openDatabases: Map<string, OpenClinicHandle>;
  activeStoreKey: () => string | null;
  activeScope: () => OpenClinicHandle["scope"] | null;
  clearActive: () => void;
  notify: () => void;
};

async function closeManagedOperatorClinicHandleUnlocked(
  context: CloseManagedHandleContext,
  storeKey: string,
  expectedGeneration?: number,
): Promise<void> {
  const handle = context.openDatabases.get(storeKey);
  if (!handle) {
    return;
  }
  if (
    expectedGeneration != null &&
    handle.scope.generation !== expectedGeneration
  ) {
    return;
  }

  blockClinicDatabaseWrites(storeKey);
  await waitForClinicDatabaseWrites(storeKey);

  context.openDatabases.delete(storeKey);
  const activeScope = context.activeScope();
  if (
    context.activeStoreKey() === storeKey &&
    activeScope &&
    sameOperatorScope(activeScope, handle.scope)
  ) {
    context.clearActive();
  }
  context.notify();
  try {
    await closeClinicDatabase(handle.database);
  } catch (error) {
    console.warn(`[ClinicDatabase] unsafeClose failed for ${storeKey}`, error);
  }
}

/** Closes one operator handle under the database lifecycle lock. */
export async function closeManagedOperatorClinicHandle(
  context: CloseManagedHandleContext,
  storeKey: string,
  expectedGeneration?: number,
  lease?: OperatorClinicLifecycleLease,
): Promise<void> {
  await withOperatorClinicLifecycleLock(
    storeKey,
    () =>
      closeManagedOperatorClinicHandleUnlocked(
        context,
        storeKey,
        expectedGeneration,
      ),
    lease,
  );
}
