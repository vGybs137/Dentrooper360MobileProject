import { File } from "expo-file-system";

import { readSqliteHeader } from "./readSqliteHeader";
import { isPlaintextSqliteHeader } from "./sqliteHeader";
import {
  MIGRATING_SUFFIX,
  PLAINTEXT_SUFFIX,
  SIDECAR_SUFFIXES,
} from "./sqliteMigration.constants";

function deleteIfExists(uri: string): void {
  const file = new File(uri);
  if (file.exists) {
    file.delete();
  }
}

/**
 * Restores a parked plaintext file when the encrypted replacement never landed,
 * then deletes migration leftovers once the live file is encrypted.
 */
export function recoverClinicSqliteMigration(databaseUri: string): void {
  const migratingUri = `${databaseUri}${MIGRATING_SUFFIX}`;
  const plaintextCopyUri = `${databaseUri}${PLAINTEXT_SUFFIX}`;
  const main = new File(databaseUri);
  const parked = new File(plaintextCopyUri);
  if (!main.exists && parked.exists) {
    parked.moveSync(main);
  }

  deleteIfExists(migratingUri);
  for (const suffix of SIDECAR_SUFFIXES) {
    deleteIfExists(`${migratingUri}${suffix}`);
    deleteIfExists(`${plaintextCopyUri}${suffix}`);
  }

  const header = readSqliteHeader(databaseUri);
  if (header && !isPlaintextSqliteHeader(header)) {
    deleteIfExists(plaintextCopyUri);
  }
}
