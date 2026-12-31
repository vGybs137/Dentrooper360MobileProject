import {
  deleteAsync,
  documentDirectory,
  readDirectoryAsync,
} from "expo-file-system/legacy";
import { Platform } from "react-native";

import { useAuthStore } from "@/core/security";

import { LEGACY_CLINIC_DB_NAME } from "./clinicDbNames.constants";
import { assertOperatorClinicDbName } from "./assertOperatorClinicDbName";
import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import { operatorStoreKey } from "./operatorStoreKey";
import { readOwnedClinicSqliteDbNames } from "./readOwnedClinicSqliteDbNames";
import { readPendingClinicSqliteDeletes } from "./readPendingClinicSqliteDeletes";
import type { PendingClinicSqliteFileDelete } from "./readPendingClinicSqliteDeletes";
import { reconcilePendingClinicSqliteFileDeletes } from "./reconcilePendingClinicSqliteFileDeletes";
import { samePendingClinicSqliteFileDelete } from "./samePendingClinicSqliteFileDelete";
import { flushPendingClinicSqliteKeyDeletes } from "./flushPendingClinicSqliteKeyDeletes";
import { confirmClinicSqliteArtifactsAbsent } from "./sqlcipher/confirmClinicSqliteArtifactsAbsent";
import { readClinicSqliteEncryptionBinding } from "./sqlcipher/readClinicSqliteEncryptionBinding";
import { protectKnownClinicSqliteFiles } from "./sqlcipher/protectKnownClinicSqliteFiles";
import { withOperatorClinicLifecycleLock } from "./withOperatorClinicLifecycleLock";
import { withPendingClinicSqliteDeletionLock } from "./withPendingClinicSqliteDeletionLock";

function clinicSqliteAppRoot(): string {
  if (Platform.OS === "android") {
    const docs = documentDirectory ?? "";
    return docs.replace(/files\/?$/, "");
  }
  return documentDirectory ?? "";
}

function isClinicSqliteFileName(name: string): boolean {
  return (
    name === `${LEGACY_CLINIC_DB_NAME}.db` ||
    name.startsWith(`${LEGACY_CLINIC_DB_NAME}.db-`) ||
    /^clinic_[a-z0-9]+(?:_[a-z0-9]+)?\.db(?:-wal|-shm|-journal)?$/i.test(name)
  );
}

/**
 * When unpaired with an empty registry, remove leftover clinic SQLite files from
 * failed prior wipes (process restart usually releases Android file locks).
 */
async function deleteOrphanedClinicSqliteFiles(): Promise<void> {
  if (useAuthStore.getState().customerId) {
    return;
  }

  const ownedDbNames = await readOwnedClinicSqliteDbNames();
  if (ownedDbNames.size > 0) {
    return;
  }

  const root = clinicSqliteAppRoot();
  if (!root) {
    return;
  }

  try {
    const entries = await readDirectoryAsync(root);
    for (const name of entries) {
      if (!isClinicSqliteFileName(name)) {
        continue;
      }
      try {
        await deleteAsync(`${root}${name}`, { idempotent: true });
      } catch {
        // Ignore locked file
      }
    }
  } catch (error) {
    console.warn("[ClinicSqlite] Orphan scan failed", error);
  }
}

async function flushOnePendingFileDelete(
  entry: PendingClinicSqliteFileDelete,
): Promise<PendingClinicSqliteFileDelete | null> {
  const storeKey =
    entry.customerId && entry.operatorId
      ? operatorStoreKey(entry.customerId, entry.operatorId)
      : entry.dbName;
  if (!storeKey) {
    return entry;
  }

  return withOperatorClinicLifecycleLock(storeKey, async () => {
    const current = await withPendingClinicSqliteDeletionLock(() =>
      readPendingClinicSqliteDeletes(),
    );
    if (
      !current.some((item) => samePendingClinicSqliteFileDelete(item, entry))
    ) {
      return null;
    }

    if (entry.customerId && entry.operatorId) {
      try {
        assertOperatorClinicDbName(
          entry.customerId,
          entry.operatorId,
          entry.dbName,
        );
      } catch {
        return entry;
      }
      const binding = await readClinicSqliteEncryptionBinding(
        entry.customerId,
        entry.operatorId,
      );
      if (
        binding &&
        entry.incarnation &&
        entry.incarnation !== "unbound" &&
        binding.incarnation !== entry.incarnation
      ) {
        return null;
      }
    }

    const ownedDbNames = await readOwnedClinicSqliteDbNames();
    if (ownedDbNames.has(entry.dbName)) {
      return entry;
    }

    const deleted = await deleteClinicSqliteFiles(entry.dbName);
    if (!deleted || !confirmClinicSqliteArtifactsAbsent(entry.dbName)) {
      return entry;
    }
    return null;
  });
}

/**
 * Best-effort unlink of SQLite files queued from a previous wipe/remove.
 * Call on cold start before any clinic database is opened.
 */
export async function flushPendingClinicSqliteDeletes(): Promise<void> {
  const pending = await withPendingClinicSqliteDeletionLock(() =>
    readPendingClinicSqliteDeletes(),
  );
  const stillPending: PendingClinicSqliteFileDelete[] = [];
  for (const entry of pending) {
    const remaining = await flushOnePendingFileDelete(entry);
    if (remaining) {
      stillPending.push(remaining);
    }
  }
  await reconcilePendingClinicSqliteFileDeletes(pending, stillPending);
  await flushPendingClinicSqliteKeyDeletes();
  await deleteOrphanedClinicSqliteFiles();
  await protectKnownClinicSqliteFiles();
}
