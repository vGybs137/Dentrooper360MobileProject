import { canonicalCustomerId } from "@/shared";

import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import { waitForClinicSyncIdle } from "./clinicSyncLock";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import { customerIdFromOperatorStoreKey } from "./operatorStoreKey";
import { queuePendingClinicSqliteKeyDelete } from "./queuePendingClinicSqliteKeyDelete";
import {
  readActiveOperatorScope,
  type ActiveOperatorScope,
} from "./readActiveOperatorScope";
import { loadClinicRegistry } from "./registry/loadClinicRegistry";
import { removeClinicRegistryEntry } from "./registry/removeClinicRegistryEntry";
import { registryEntriesForCustomer } from "./registry/registryEntriesForCustomer";
import { sameOperatorScope } from "./sameOperatorScope";

type DeleteContext = {
  openScopes: Map<string, OpenClinicHandle>;
  activeStoreKey: string | null;
  closeOpenHandle: (storeKey: string, generation?: number) => Promise<void>;
  unlinkClinicFiles: (dbName: string) => Promise<boolean>;
  inspectUnsyncedChanges: (storeKey: string) => Promise<boolean>;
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

  await waitForClinicSyncIdle(id);
  assertLiveDeleteScope(captured, id);

  const registry = await loadClinicRegistry();
  assertLiveDeleteScope(captured, id);

  for (const [key, entry] of registryEntriesForCustomer(registry, id)) {
    if (!entry.operatorId || entry.operatorId !== captured.operatorId) {
      continue;
    }

    const dbName = assertOperatorClinicDbName(
      captured.customerId,
      captured.operatorId,
      entry.dbName,
    );
    const handle = context.openScopes.get(key);
    if (handle && !sameOperatorScope(handle.scope, captured)) {
      throw new Error(
        "Cannot remove clinic data while another session holds this database.",
      );
    }

    let unsynced: boolean;
    try {
      unsynced = await context.inspectUnsyncedChanges(key);
    } catch {
      throw new Error(
        "Cannot remove clinic data because pending-work status could not be established.",
      );
    }
    assertLiveDeleteScope(captured, id);
    if (unsynced) {
      throw new Error(
        "Cannot remove clinic data while there are unsynced local changes. Sync first.",
      );
    }

    await context.closeOpenHandle(key, captured.generation);
    assertLiveDeleteScope(captured, id);

    const deleted = await context.unlinkClinicFiles(dbName);
    if (!deleted) {
      await queuePendingClinicSqliteKeyDelete({
        customerId: captured.customerId,
        operatorId: captured.operatorId,
        dbName,
      });
      continue;
    }

    await context.destroyOperatorKey(
      captured.customerId,
      captured.operatorId,
      dbName,
    );
  }

  if (customerIdFromOperatorStoreKey(context.activeStoreKey) === id) {
    context.clearActiveIfCustomer(id);
  }
  context.notify();
  await removeClinicRegistryEntry(id, captured.operatorId);
}
