const CLINIC_SQLITE_KEY_HEX = /^[0-9a-f]{64}$/;

export const CLINIC_SQLITE_KEY_STORAGE_KEY = "clinic.sqliteKey.v1";

/**
 * The clinic database key is stored with this SecureStore accessibility and no other.
 * `WHEN_UNLOCKED_THIS_DEVICE_ONLY` keeps the key out of iCloud and device transfer.
 */
export function clinicSqliteKeyStorageOptions<T extends number>(accessibility: {
  WHEN_UNLOCKED_THIS_DEVICE_ONLY: T;
}): { keychainAccessible: T } {
  return {
    keychainAccessible: accessibility.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
  };
}

export function isClinicSqliteKeyHex(value: string): boolean {
  return CLINIC_SQLITE_KEY_HEX.test(value);
}

/** SQLCipher raw 256-bit key. Hex is validated so the statement cannot be injected. */
export function toSqlcipherRawKeyPragma(hexKey: string): string {
  if (!isClinicSqliteKeyHex(hexKey)) {
    throw new Error("Clinic database key is not a 32-byte hex string.");
  }

  return `PRAGMA key = "x'${hexKey}'"`;
}

export function sqlcipherAttachStatement(
  databasePath: string,
  schemaName: string,
  hexKey: string,
): string {
  if (!isClinicSqliteKeyHex(hexKey)) {
    throw new Error("Clinic database key is not a 32-byte hex string.");
  }

  if (!/^[A-Za-z_][A-Za-z0-9_]*$/.test(schemaName)) {
    throw new Error("SQLCipher attach schema name is invalid.");
  }

  return `ATTACH DATABASE '${escapeSqlString(databasePath)}' AS ${schemaName} KEY "x'${hexKey}'"`;
}

export function escapeSqlString(value: string): string {
  return value.replaceAll("'", "''");
}

export function fileUriToSqlitePath(uri: string): string {
  if (!uri.startsWith("file://")) {
    return uri;
  }

  return decodeURIComponent(uri.slice("file://".length));
}

export function splitDatabaseUri(uri: string): {
  directory: string;
  databaseName: string;
} {
  const slash = uri.lastIndexOf("/");
  if (slash <= 0 || slash === uri.length - 1) {
    throw new Error(`Clinic database URI is not a file path: ${uri}`);
  }

  return {
    directory: uri.slice(0, slash),
    databaseName: uri.slice(slash + 1),
  };
}

export function sqliteOpenLocation(uri: string): {
  directory: string;
  databaseName: string;
} {
  return splitDatabaseUri(fileUriToSqlitePath(uri));
}
