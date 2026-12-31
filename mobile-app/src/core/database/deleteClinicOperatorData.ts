import type { Database } from "@nozbe/watermelondb";
import { hasUnsyncedChanges as watermelonHasUnsyncedChanges } from "@nozbe/watermelondb/sync";

import { canonicalCustomerId } from "@/shared";

import { waitForClinicSyncIdle } from "./clinicSyncLock";
import { customerIdFromOperatorStoreKey } from "./operatorStoreKey";
import { loadClinicRegistry } from "./registry/loadClinicRegistry";
import { removeClinicRegistryEntry } from "./registry/removeClinicRegistryEntry";
import { registryEntriesForCustomer } from "./registry/registryEntriesForCustomer";

type DeleteContext = {
  openDatabases: Map<string, Database>;
  activeStoreKey: string | null;
  closeOpenHandle: (storeKey: string) => Promise<void>;
  unlinkClinicFiles: (dbName: string) => Promise<void>;
  clearActiveIfCustomer: (customerId: string) => void;
  notify: () => void;
};

/** Closes and deletes every operator store for one clinic registration. */
export async function deleteClinicOperatorData(
  context: DeleteContext,
  customerId: string,
): Promise<void> {
  const id = canonicalCustomerId(customerId);
  if (!id) {
    return;
  }

  await waitForClinicSyncIdle(id);

  const registry = await loadClinicRegistry();
  for (const [key, entry] of registryEntriesForCustomer(registry, id)) {
    const openDb = context.openDatabases.get(key);
    if (openDb) {
      const unsynced = await watermelonHasUnsyncedChanges({ database: openDb });
      if (unsynced) {
        throw new Error(
          "Cannot remove clinic data while there are unsynced local changes. Sync first.",
        );
      }
    }
    await context.closeOpenHandle(key);
    if (entry.dbName) {
      await context.unlinkClinicFiles(entry.dbName);
    }
  }

  if (customerIdFromOperatorStoreKey(context.activeStoreKey) === id) {
    context.clearActiveIfCustomer(id);
  }
  context.notify();
  await removeClinicRegistryEntry(id);
}
