import { canonicalCustomerId } from "@/shared";

import { waitForClinicSyncIdle } from "./clinicSyncLock";
import { deleteOneOperatorClinicStore } from "./deleteOneOperatorClinicStore";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import { customerIdFromOperatorStoreKey } from "./operatorStoreKey";
import {
  readActiveOperatorScope,
  type ActiveOperatorScope,
} from "./readActiveOperatorScope";
import { loadClinicRegistry } from "./registry/loadClinicRegistry";
import { removeClinicRegistryEntry } from "./registry/removeClinicRegistryEntry";
import { registryEntriesForCustomer } from "./registry/registryEntriesForCustomer";
import { sameOperatorScope } from "./sameOperatorScope";
import {
  withOperatorClinicLifecycleLock,
  type OperatorClinicLifecycleLease,
} from "./withOperatorClinicLifecycleLock";

type DeleteContext = {
  openScopes: Map<string, OpenClinicHandle>;
  activeStoreKey: string | null;
  closeOpenHandle: (
    storeKey: string,
    generation?: number,
    lease?: OperatorClinicLifecycleLease,
  ) => Promise<void>;
  unlinkClinicFiles: (dbName: string) => Promise<boolean>;
  inspectUnsyncedChanges: (
    storeKey: string,
    lease: OperatorClinicLifecycleLease,
  ) => Promise<boolean>;
  destroyOperatorKey: (
    customerId: string,
    operatorId: string,
    dbName: string,
  ) => Promise<void>;
  clearActiveIfCustomer: (customerId: string) => void;
  notify: () => void;
};

function assertLiveDeleteScope(
  captured: ActiveOperatorScope,
  customerId: string,
): void {
  const live = readActiveOperatorScope();
  if (
    !sameOperatorScope(captured, live) ||
    captured.customerId !== customerId
  ) {
    throw new Error(
      "Clinic database removal was discarded after the operator session changed.",
    );
  }
}

async function deleteClinicOperatorDataUnlocked(
  context: DeleteContext,
  captured: ActiveOperatorScope,
  customerId: string,
  lease: OperatorClinicLifecycleLease,
): Promise<void> {
  await waitForClinicSyncIdle(customerId);
  assertLiveDeleteScope(captured, customerId);

  const registry = await loadClinicRegistry();
  assertLiveDeleteScope(captured, customerId);

  for (const [key, entry] of registryEntriesForCustomer(registry, customerId)) {
    if (!entry.operatorId || entry.operatorId !== captured.operatorId) {
      continue;
    }
    await deleteOneOperatorClinicStore(
      context,
      captured,
      key,
      entry,
      lease,
      readActiveOperatorScope,
    );
    assertLiveDeleteScope(captured, customerId);
  }

  if (customerIdFromOperatorStoreKey(context.activeStoreKey) === customerId) {
    context.clearActiveIfCustomer(customerId);
  }
  context.notify();
  await removeClinicRegistryEntry(customerId, captured.operatorId);
}

/**
 * Closes and deletes the current operator's store for one clinic.
 * Other operators' sealed files stay on disk so unsynced work is preserved.
 */
export async function deleteClinicOperatorData(
  context: DeleteContext,
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  const captured = readActiveOperatorScope();
  if (!captured || captured.customerId !== id) {
    throw new Error(
      "Cannot remove clinic data without an inspectable operator session.",
    );
  }

  await withOperatorClinicLifecycleLock(captured.storeKey, (lease) =>
    deleteClinicOperatorDataUnlocked(context, captured, id, lease),
  );
}
