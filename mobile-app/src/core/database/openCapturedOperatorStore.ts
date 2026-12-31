import type { Database } from "@nozbe/watermelondb";

import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import { bindClinicDatabaseWriteBoundary } from "./bindClinicDatabaseWriteBoundary";
import { closeClinicDatabase } from "./closeClinicDatabase";
import { openBoundClinicDatabase } from "./clinicDatabaseOpener";
import {
  isClinicDatabaseRemovalInProgress,
  unblockClinicDatabaseWrites,
} from "./clinicDatabaseWriteGate";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import { readActiveOperatorScope } from "./readActiveOperatorScope";
import { getOrCreateClinicRegistryEntry } from "./registry/getOrCreateClinicRegistryEntry";
import { sameOperatorScope } from "./sameOperatorScope";
import { confirmClinicSqliteEncryptionBindingAfterOpen } from "./sqlcipher/confirmClinicSqliteEncryptionBindingAfterOpen";
import {
  withOperatorClinicLifecycleLock,
  type OperatorClinicLifecycleLease,
} from "./withOperatorClinicLifecycleLock";

type OpenCapturedStoreContext = {
  isExclusiveWipe: () => boolean;
  openDatabases: Map<string, OpenClinicHandle>;
  notify: () => void;
};

async function openCapturedOperatorStoreUnlocked(
  context: OpenCapturedStoreContext,
  captured: ActiveOperatorScope,
  lease: OperatorClinicLifecycleLease,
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
  if (!entry.operatorId || entry.operatorId !== captured.operatorId) {
    throw new Error(
      "Refusing to open a clinical database that is not bound to the signed-in operator.",
    );
  }
  const dbName = assertOperatorClinicDbName(
    captured.customerId,
    captured.operatorId,
    entry.dbName,
  );

  const database = await openBoundClinicDatabase(dbName, captured, lease);
  await confirmClinicSqliteEncryptionBindingAfterOpen(dbName, captured);
  bindClinicDatabaseWriteBoundary(database, captured.storeKey);
  if (!isClinicDatabaseRemovalInProgress(captured.storeKey)) {
    unblockClinicDatabaseWrites(captured.storeKey);
  }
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

/**
 * Opens one captured operator store and publishes the handle only if the same
 * session is still live after the asynchronous open.
 */
export async function openCapturedOperatorStore(
  context: OpenCapturedStoreContext,
  captured: ActiveOperatorScope,
  lease?: OperatorClinicLifecycleLease,
): Promise<Database> {
  return withOperatorClinicLifecycleLock(
    captured.storeKey,
    (held) => openCapturedOperatorStoreUnlocked(context, captured, held),
    lease,
  );
}
