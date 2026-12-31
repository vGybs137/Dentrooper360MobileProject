import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import { readClinicSqliteFileHeader } from "./sqlcipher/clinicSqliteFileProbe";
import { deleteClinicSqliteOperatorKey } from "./sqlcipher/deleteClinicSqliteOperatorKey";
import { readPendingClinicSqliteKeyDeletes } from "./readPendingClinicSqliteKeyDeletes";
import { loadClinicRegistry } from "./registry/loadClinicRegistry";
import { writePendingClinicSqliteKeyDeletes } from "./writePendingClinicSqliteKeyDeletes";
import type { PendingClinicSqliteKeyDelete } from "./readPendingClinicSqliteKeyDeletes";

/**
 * Completes interrupted operator-key destruction after encrypted files are gone.
 * A still-referenced registry filename keeps the key.
 */
export async function flushPendingClinicSqliteKeyDeletes(): Promise<void> {
  const pending = await readPendingClinicSqliteKeyDeletes();
  if (pending.length === 0) {
    return;
  }

  const registry = await loadClinicRegistry();
  const ownedDbNames = new Set(
    Object.values(registry.clinics)
      .map((entry) => entry.dbName)
      .filter((dbName) => Boolean(dbName)),
  );
  const stillPending: PendingClinicSqliteKeyDelete[] = [];

  for (const entry of pending) {
    if (ownedDbNames.has(entry.dbName)) {
      stillPending.push(entry);
      continue;
    }

    await deleteClinicSqliteFiles(entry.dbName);
    if (readClinicSqliteFileHeader(entry.dbName)) {
      stillPending.push(entry);
      continue;
    }

    try {
      await deleteClinicSqliteOperatorKey(entry.customerId, entry.operatorId);
    } catch {
      stillPending.push(entry);
    }
  }

  await writePendingClinicSqliteKeyDeletes(stillPending);
}
