import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import type { OpenClinicHandle } from "./openClinicHandle.types";
import { queueFailedOperatorClinicDeletion } from "./queueFailedOperatorClinicDeletion";
import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import { readClinicSqliteDeletionIncarnation } from "./readClinicSqliteDeletionIncarnation";
import type { ClinicRegistryEntry } from "./registry/clinicRegistry.types";
import { sameOperatorScope } from "./sameOperatorScope";
import type { OperatorClinicLifecycleLease } from "./withOperatorClinicLifecycleLock";

type DeleteOneContext = {
  openScopes: Map<string, OpenClinicHandle>;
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
};

function assertLiveDeleteScope(
  captured: ActiveOperatorScope,
  live: ActiveOperatorScope | null,
): void {
  if (!live || live.storeKey !== captured.storeKey) {
    throw new Error(
      "Clinic database removal was discarded after the operator session changed.",
    );
  }
}

/** Inspects, closes and deletes one verified operator store. */
export async function deleteOneOperatorClinicStore(
  context: DeleteOneContext,
  captured: ActiveOperatorScope,
  storeKey: string,
  entry: ClinicRegistryEntry,
  lease: OperatorClinicLifecycleLease,
  readLiveScope: () => ActiveOperatorScope | null,
): Promise<void> {
  const dbName = assertOperatorClinicDbName(
    captured.customerId,
    captured.operatorId,
    entry.dbName,
  );
  const handle = context.openScopes.get(storeKey);
  if (handle && !sameOperatorScope(handle.scope, captured)) {
    throw new Error(
      "Cannot remove clinic data while another session holds this database.",
    );
  }

  let unsynced: boolean;
  try {
    unsynced = await context.inspectUnsyncedChanges(storeKey, lease);
  } catch {
    throw new Error(
      "Cannot remove clinic data because pending-work status could not be established.",
    );
  }
  assertLiveDeleteScope(captured, readLiveScope());
  if (unsynced) {
    throw new Error(
      "Cannot remove clinic data while there are unsynced local changes. Sync first.",
    );
  }

  await context.closeOpenHandle(storeKey, captured.generation, lease);
  assertLiveDeleteScope(captured, readLiveScope());

  const incarnation = await readClinicSqliteDeletionIncarnation(
    captured.customerId,
    captured.operatorId,
  );
  const deleted = await context.unlinkClinicFiles(dbName);
  if (!deleted) {
    await queueFailedOperatorClinicDeletion(
      captured.customerId,
      captured.operatorId,
      dbName,
      incarnation,
    );
    return;
  }

  await context.destroyOperatorKey(
    captured.customerId,
    captured.operatorId,
    dbName,
  );
}
