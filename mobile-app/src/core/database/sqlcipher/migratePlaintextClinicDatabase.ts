import { File } from "expo-file-system";
import * as SQLite from "expo-sqlite";

import { fileUriToSqlitePath } from "./fileUriToSqlitePath";
import { readSqliteHeader } from "./readSqliteHeader";
import { recoverClinicSqliteMigration } from "./recoverClinicSqliteMigration";
import { sqlcipherAttachStatement } from "./sqlcipherAttachStatement";
import { isPlaintextSqliteHeader } from "./sqliteHeader";
import {
  MIGRATING_SUFFIX,
  PLAINTEXT_SUFFIX,
  SIDECAR_SUFFIXES,
} from "./sqliteMigration.constants";
import { sqliteOpenLocation } from "./sqliteOpenLocation";
import { toSqlcipherRawKeyPragma } from "./toSqlcipherRawKeyPragma";

function deleteIfExists(uri: string): void {
  const file = new File(uri);
  if (file.exists) {
    file.delete();
  }
}

function deleteSidecars(databaseUri: string): void {
  for (const suffix of SIDECAR_SUFFIXES) {
    deleteIfExists(`${databaseUri}${suffix}`);
  }
}

function readUserVersion(database: SQLite.SQLiteDatabase): number {
  const row = database.getFirstSync<Record<string, unknown>>("PRAGMA user_version");
  const value = row ? Object.values(row)[0] : 0;
  const version = typeof value === "number" ? value : Number(value);
  if (!Number.isInteger(version) || version < 0) {
    throw new Error("Clinic database schema version is unreadable.");
  }
  return version;
}

function assertReadablePlaintext(database: SQLite.SQLiteDatabase): void {
  const row = database.getFirstSync<Record<string, unknown>>(
    "SELECT count(*) AS table_count FROM sqlite_master",
  );
  if (!row || typeof row.table_count !== "number") {
    throw new Error("Plaintext clinic database could not be read for encryption.");
  }
}

function assertEncryptedCopy(
  uri: string,
  keyHex: string,
  expectedVersion: number,
): void {
  const header = readSqliteHeader(uri);
  if (!header || isPlaintextSqliteHeader(header)) {
    throw new Error("Encrypted clinic database was still plaintext.");
  }

  const { directory, databaseName } = sqliteOpenLocation(uri);
  const database = SQLite.openDatabaseSync(databaseName, undefined, directory);
  try {
    const cipher = database.getFirstSync<{ cipher_version: string | null }>(
      "PRAGMA cipher_version",
    );
    if (cipher?.cipher_version == null) {
      throw new Error(
        "SQLCipher is not available in this build, so the clinic database would not be encrypted.",
      );
    }
    database.execSync(toSqlcipherRawKeyPragma(keyHex));
    const master = database.getFirstSync<Record<string, unknown>>(
      "SELECT count(*) AS table_count FROM sqlite_master",
    );
    if (!master) {
      throw new Error("Encrypted clinic database could not be read back.");
    }
    if (readUserVersion(database) !== expectedVersion) {
      throw new Error("Encrypted clinic database lost its schema version.");
    }
  } finally {
    database.closeSync();
  }
}

/**
 * Copies a plaintext clinic database into a SQLCipher file.
 * The original file is left in place when export or verification fails.
 */
export function migratePlaintextClinicDatabase(
  databaseUri: string,
  keyHex: string,
): void {
  const migratingUri = `${databaseUri}${MIGRATING_SUFFIX}`;
  const plaintextCopyUri = `${databaseUri}${PLAINTEXT_SUFFIX}`;
  deleteIfExists(migratingUri);

  const { directory, databaseName } = sqliteOpenLocation(databaseUri);
  const plaintext = SQLite.openDatabaseSync(databaseName, undefined, directory);
  let userVersion = 0;
  try {
    assertReadablePlaintext(plaintext);
    userVersion = readUserVersion(plaintext);
    plaintext.execSync("PRAGMA wal_checkpoint(TRUNCATE)");
    plaintext.execSync(
      sqlcipherAttachStatement(
        fileUriToSqlitePath(migratingUri),
        "encrypted",
        keyHex,
      ),
    );
    const exported = plaintext.getFirstSync<Record<string, unknown>>(
      "SELECT sqlcipher_export('encrypted')",
    );
    const status = exported ? Number(Object.values(exported)[0]) : Number.NaN;
    if (status !== 0) {
      throw new Error("sqlcipher_export did not finish the clinic database.");
    }
    if (!Number.isInteger(userVersion) || userVersion < 0) {
      throw new Error("Clinic database schema version is invalid.");
    }
    plaintext.execSync(`PRAGMA encrypted.user_version = ${userVersion}`);
    plaintext.execSync("DETACH DATABASE encrypted");
  } catch (error) {
    try {
      plaintext.closeSync();
    } catch {
      // The migration error is reported below.
    }
    deleteIfExists(migratingUri);
    throw error;
  }
  plaintext.closeSync();

  try {
    assertEncryptedCopy(migratingUri, keyHex, userVersion);
  } catch (error) {
    deleteIfExists(migratingUri);
    throw error;
  }

  deleteSidecars(databaseUri);
  const original = new File(databaseUri);
  const parked = new File(plaintextCopyUri);
  deleteIfExists(plaintextCopyUri);
  original.moveSync(parked);
  try {
    new File(migratingUri).moveSync(new File(databaseUri));
  } catch (error) {
    if (parked.exists && !new File(databaseUri).exists) {
      parked.moveSync(new File(databaseUri));
    }
    deleteIfExists(migratingUri);
    throw error;
  }

  deleteIfExists(plaintextCopyUri);
  deleteSidecars(databaseUri);
  recoverClinicSqliteMigration(databaseUri);
}
