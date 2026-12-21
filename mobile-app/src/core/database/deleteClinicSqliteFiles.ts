import { deleteAsync } from "expo-file-system/legacy";

import { clinicSqliteFileUri } from "./clinicSqliteFileUri";

function sidecarUris(dbUri: string): string[] {
  return [`${dbUri}-wal`, `${dbUri}-shm`, `${dbUri}-journal`];
}

function delay(ms: number): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

async function tryDeleteUri(uri: string): Promise<boolean> {
  try {
    await deleteAsync(uri, { idempotent: true });
    return true;
  } catch {
    return false;
  }
}

/** Deletes the clinic SQLite file and WAL/SHM sidecars. Returns false if any target stayed locked. */
export async function deleteClinicSqliteFiles(dbName: string): Promise<boolean> {
  const dbUri = clinicSqliteFileUri(dbName);
  const targets = [dbUri, ...sidecarUris(dbUri)];
  let allDeleted = true;

  for (const uri of targets) {
    let deleted = await tryDeleteUri(uri);
    if (!deleted) {
      // File often stays locked briefly after unsafeClose / process handoff.
      for (const waitMs of [50, 150, 400]) {
        await delay(waitMs);
        deleted = await tryDeleteUri(uri);
        if (deleted) {
          break;
        }
      }
    }

    if (!deleted) {
      allDeleted = false;
      console.warn(`[ClinicSqlite] Failed to delete ${uri} (still locked)`);
    }
  }

  return allDeleted;
}
