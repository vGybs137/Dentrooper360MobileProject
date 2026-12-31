import {
  deleteAsync,
  documentDirectory,
  readDirectoryAsync,
} from "expo-file-system/legacy";
import { Platform } from "react-native";

import { useAuthStore } from "@/core/security";

import { LEGACY_CLINIC_DB_NAME } from "./clinicDbNames.constants";
import { loadClinicRegistry } from "./registry/loadClinicRegistry";
import { deleteClinicSqliteFiles } from "./deleteClinicSqliteFiles";
import { readPendingClinicSqliteDeletes } from "./readPendingClinicSqliteDeletes";
import { writePendingClinicSqliteDeletes } from "./writePendingClinicSqliteDeletes";
import { flushPendingClinicSqliteKeyDeletes } from "./flushPendingClinicSqliteKeyDeletes";
import { protectKnownClinicSqliteFiles } from "./sqlcipher/protectKnownClinicSqliteFiles";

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

  const registry = await loadClinicRegistry();
  if (Object.keys(registry.clinics).length > 0) {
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

/**
 * Best-effort unlink of SQLite files queued from a previous wipe/remove.
 * Call on cold start before any clinic database is opened.
 */
export async function flushPendingClinicSqliteDeletes(): Promise<void> {
  const pending = await readPendingClinicSqliteDeletes();
  const registry = await loadClinicRegistry();
  const ownedDbNames = new Set(
    Object.values(registry.clinics)
      .map((entry) => entry.dbName)
      .filter((dbName) => Boolean(dbName)),
  );
  const stillPending: string[] = [];
  for (const dbName of pending) {
    if (ownedDbNames.has(dbName)) {
      stillPending.push(dbName);
      continue;
    }
    const deleted = await deleteClinicSqliteFiles(dbName);
    if (!deleted) {
      stillPending.push(dbName);
    }
  }
  await writePendingClinicSqliteDeletes(stillPending);
  await flushPendingClinicSqliteKeyDeletes();
  await deleteOrphanedClinicSqliteFiles();
  await protectKnownClinicSqliteFiles();
}
