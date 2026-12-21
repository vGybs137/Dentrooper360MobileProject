import { escapeSqlString } from "./escapeSqlString";
import { isClinicSqliteKeyHex } from "./isClinicSqliteKeyHex";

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
