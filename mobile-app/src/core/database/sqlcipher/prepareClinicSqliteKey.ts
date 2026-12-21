import { deleteClinicSqliteFiles } from "../deleteClinicSqliteFiles";
import { clinicSqliteFileUri } from "../clinicSqliteFileUri";

import { getOrCreateClinicSqliteKey } from "./getOrCreateClinicSqliteKey";
import { migratePlaintextClinicDatabase } from "./migratePlaintextClinicDatabase";
import { readClinicSqliteKey } from "./readClinicSqliteKey";
import { readSqliteHeader } from "./readSqliteHeader";
import { recoverClinicSqliteMigration } from "./recoverClinicSqliteMigration";
import { isPlaintextSqliteHeader } from "./sqliteHeader";

/**
 * Returns the device key for `dbName`, encrypting a plaintext file first.
 * An encrypted file whose key is gone is deleted so sync can refill it.
 * A failed plaintext migration leaves the original file and throws.
 */
export async function prepareClinicSqliteKey(dbName: string): Promise<string> {
  const uri = clinicSqliteFileUri(dbName);
  recoverClinicSqliteMigration(uri);
  const header = readSqliteHeader(uri);
  if (!header) {
    return getOrCreateClinicSqliteKey();
  }

  if (isPlaintextSqliteHeader(header)) {
    const key = await getOrCreateClinicSqliteKey();
    try {
      migratePlaintextClinicDatabase(uri, key);
    } catch (error) {
      console.error(
        `[ClinicDatabase] Left plaintext "${dbName}" in place because encryption failed`,
        error,
      );
      throw error;
    }
    return key;
  }

  const key = await readClinicSqliteKey();
  if (key) {
    return key;
  }

  const deleted = await deleteClinicSqliteFiles(dbName);
  if (!deleted) {
    throw new Error(
      `Encrypted clinic database "${dbName}" has no device key and could not be removed.`,
    );
  }

  return getOrCreateClinicSqliteKey();
}
