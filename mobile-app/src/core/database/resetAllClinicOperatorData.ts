import type { Database } from "@nozbe/watermelondb";

import { LEGACY_CLINIC_DB_NAME } from "./clinicDbNames.constants";
import { waitForClinicSyncIdle } from "./clinicSyncLock";
import { destroyWipedClinicSqliteKeys } from "./destroyWipedClinicSqliteKeys";
import { customerIdFromOperatorStoreKey } from "./operatorStoreKey";
import { clearClinicRegistry } from "./registry/clearClinicRegistry";
import { listWarmClinicIds } from "./registry/listWarmClinicIds";
import { loadClinicRegistry } from "./registry/loadClinicRegistry";

type ResetContext = {
  openDatabases: Map<string, Database>;
  activeStoreKey: string | null;
  closeOpenHandle: (storeKey: string) => Promise<void>;
  unlinkClinicFiles: (dbName: string) => Promise<void>;
  clearAllHandles: () => void;
};

async function closeWipeStore(
  context: ResetContext,
  storeKey: string,
): Promise<void> {
  const customerId = customerIdFromOperatorStoreKey(storeKey);
  if (customerId) {
    await waitForClinicSyncIdle(customerId);
  }
  await context.closeOpenHandle(storeKey);
}

/** Support wipe of every known clinic/operator SQLite file and the registry. */
export async function resetAllClinicOperatorData(
  context: ResetContext,
): Promise<void> {
  const warmIds = await listWarmClinicIds();
  const registry = await loadClinicRegistry();
  const storeKeys = new Set<string>([
    ...warmIds,
    ...Object.keys(registry.clinics),
    ...context.openDatabases.keys(),
    ...(context.activeStoreKey ? [context.activeStoreKey] : []),
  ]);

  const dbNames = new Set<string>([LEGACY_CLINIC_DB_NAME]);
  for (const storeKey of storeKeys) {
    const entry = registry.clinics[storeKey];
    if (entry?.dbName) {
      dbNames.add(entry.dbName);
    }
    await closeWipeStore(context, storeKey);
  }

  for (const storeKey of [...context.openDatabases.keys()]) {
    await context.closeOpenHandle(storeKey);
  }

  context.clearAllHandles();
  await new Promise((resolve) => setTimeout(resolve, 100));

  for (const dbName of dbNames) {
    await context.unlinkClinicFiles(dbName);
  }

  const wiped = await destroyWipedClinicSqliteKeys(dbNames);
  if (!wiped) {
    throw new Error(
      "Clinic database wipe could not confirm that every encrypted file is gone. Keys were left in place.",
    );
  }
  await clearClinicRegistry();
}
