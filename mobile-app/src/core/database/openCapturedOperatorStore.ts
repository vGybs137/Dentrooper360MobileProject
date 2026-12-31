import type { Database } from "@nozbe/watermelondb";

import { closeClinicDatabase } from "./closeClinicDatabase";
import { openBoundClinicDatabase } from "./clinicDatabaseOpener";
import { isLegacyClinicDbName } from "./isLegacyClinicDbName";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import { readActiveOperatorScope } from "./readActiveOperatorScope";
import { getOrCreateClinicRegistryEntry } from "./registry/getOrCreateClinicRegistryEntry";
import { sameOperatorScope } from "./sameOperatorScope";

type OpenCapturedStoreContext = {
  isExclusiveWipe: () => boolean;
  openDatabases: Map<string, OpenClinicHandle>;
  notify: () => void;
};

/**
 * Opens one captured operator store and publishes the handle only if the same
 * session is still live after the asynchronous open.
 */
export async function openCapturedOperatorStore(
  context: OpenCapturedStoreContext,
  captured: ActiveOperatorScope,
): Promise<Database> {
  if (
    context.isExclusiveWipe() ||
    !sameOperatorScope(captured, readActiveOperatorScope())
  ) {
    throw new Error(
      "Clinic database opens are suspended while signing out.",
    );
  }

  const entry = await getOrCreateClinicRegistryEntry(
    captured.customerId,
    captured.operatorId,
  );
  if (!sameOperatorScope(captured, readActiveOperatorScope())) {
    throw new Error(
      "Clinic database open was discarded after the operator session changed.",
    );
  }
  if (
    !entry.operatorId ||
    entry.operatorId !== captured.operatorId ||
    isLegacyClinicDbName(entry.dbName) ||
    !entry.dbName
  ) {
    throw new Error(
      "Refusing to open a clinical database that is not bound to the signed-in operator.",
    );
  }

  const database = await openBoundClinicDatabase(entry.dbName);
  if (
    context.isExclusiveWipe() ||
    !sameOperatorScope(captured, readActiveOperatorScope())
  ) {
    try {
      await closeClinicDatabase(database);
    } catch {
      // A stale open must not attach to the newly active operator.
    }
    throw new Error(
      "Clinic database open was discarded after the operator session changed.",
    );
  }

  context.openDatabases.set(captured.storeKey, { database, scope: captured });
  context.notify();
  return database;
}
