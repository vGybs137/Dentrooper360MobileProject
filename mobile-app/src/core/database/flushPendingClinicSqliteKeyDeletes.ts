import { assertPendingClinicSqliteKeyDelete } from "./assertPendingClinicSqliteKeyDelete";
import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import { operatorStoreKey } from "./operatorStoreKey";
import { readOwnedClinicSqliteDbNames } from "./readOwnedClinicSqliteDbNames";
import { readPendingClinicSqliteKeyDeletes } from "./readPendingClinicSqliteKeyDeletes";
import { reconcilePendingClinicSqliteKeyDeletes } from "./reconcilePendingClinicSqliteKeyDeletes";
import { samePendingClinicSqliteKeyDelete } from "./samePendingClinicSqliteKeyDelete";
import { withPendingClinicSqliteDeletionLock } from "./withPendingClinicSqliteDeletionLock";
import { confirmClinicSqliteArtifactsAbsent } from "./sqlcipher/confirmClinicSqliteArtifactsAbsent";
import { deleteClinicSqliteOperatorKey } from "./sqlcipher/deleteClinicSqliteOperatorKey";
import { readClinicSqliteEncryptionBinding } from "./sqlcipher/readClinicSqliteEncryptionBinding";
import { withOperatorClinicLifecycleLock } from "./withOperatorClinicLifecycleLock";
import type { PendingClinicSqliteKeyDelete } from "./readPendingClinicSqliteKeyDeletes";

async function flushOnePendingKeyDelete(
  entry: PendingClinicSqliteKeyDelete,
): Promise<PendingClinicSqliteKeyDelete | null> {
  let verified: PendingClinicSqliteKeyDelete;
  try {
    verified = assertPendingClinicSqliteKeyDelete(entry);
  } catch {
    return entry;
  }

  const storeKey = operatorStoreKey(verified.customerId, verified.operatorId);
  if (!storeKey) {
    return verified;
  }

  return withOperatorClinicLifecycleLock(storeKey, async () => {
    const current = await withPendingClinicSqliteDeletionLock(() =>
      readPendingClinicSqliteKeyDeletes(),
    );
    if (
      !current.some((item) => samePendingClinicSqliteKeyDelete(item, verified))
    ) {
      return null;
    }

    const ownedDbNames = await readOwnedClinicSqliteDbNames();
    if (ownedDbNames.has(verified.dbName)) {
      return verified;
    }

    const binding = await readClinicSqliteEncryptionBinding(
      verified.customerId,
      verified.operatorId,
    );
    if (
      binding &&
      verified.incarnation !== "unbound" &&
      binding.incarnation !== verified.incarnation
    ) {
      return null;
    }

    await deleteClinicSqliteFiles(verified.dbName);
    if (!confirmClinicSqliteArtifactsAbsent(verified.dbName)) {
      return verified;
    }

    try {
      await deleteClinicSqliteOperatorKey(
        verified.customerId,
        verified.operatorId,
      );
      return null;
    } catch {
      return verified;
    }
  });
}

/**
 * Completes interrupted operator-key destruction after encrypted files are gone.
 * A still-referenced registry filename or a newer incarnation keeps the key.
 */
export async function flushPendingClinicSqliteKeyDeletes(): Promise<void> {
  const pending = await withPendingClinicSqliteDeletionLock(() =>
    readPendingClinicSqliteKeyDeletes(),
  );
  if (pending.length === 0) {
    return;
  }

  const stillPending: PendingClinicSqliteKeyDelete[] = [];
  for (const entry of pending) {
    const remaining = await flushOnePendingKeyDelete(entry);
    if (remaining) {
      stillPending.push(remaining);
    }
  }

  await reconcilePendingClinicSqliteKeyDeletes(pending, stillPending);
}
